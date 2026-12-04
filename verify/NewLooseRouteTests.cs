using System;
using System.Linq;
using ScavengerTeams;

internal static partial class RegressionTests
{
    private static void RunNewLooseRouteTests()
    {
        var routes=new[]{TeamDefinitions.Glass,TeamDefinitions.Wire,TeamDefinitions.BeerBottle,TeamDefinitions.Screws};
        foreach(var route in routes)
        {
            var team=route;
            Check(team.Key+" supplies eighteen native loose units without junk, crates or wine-container substitution",()=>
            {
                BuyThrough(team,3); var client=Visit(team,11);
                Require(Stock.Count==18 && Stock.All(i=>i.identifier==team.MaterialId),"wrong loose stock or unwanted junk");
                Require(Stock.All(i=>i.IsTag("NATIVE_"+team.MaterialId)),"native factory not preserved");
                Require(!DirectoryMaster.Factories.ContainsKey(team.CrateId),"unrequested resource crate registered");
                Require(client.wholesaleDiscount==-50,"first offer not half price");
                Require(TeamStateRepository.Read(team).nextDay==14,"cadence changed");
                client.onItemSold(Stock.Last(),1); Reload();
                Require(Visit(team,11).wholesaleDiscount==-50 && Stock.Count==17,"partial reload refilled stock");
                Require(Stock.All(i=>i.identifier==team.MaterialId),"reloaded a different resource");
                PlayerStore.Instance.currentClientInstance.GetClientBlueprint().OnDismiss();
                Require(Visit(team,14).wholesaleDiscount==-15 && Stock.Count==18,"subsequent wholesale wrong");
            });
            Check(team.Key+" phone controls persist through upgrade and resume without renewing the first discount",()=>
            {
                BuyUpgrade(1,team); var first=Visit(team,11); first.OnDismiss();
                StoreStation.Day=12;
                var index=TeamDefinitions.All.ToList().IndexOf(team);
                SelectPhone(Call(),index); BuyUpgrade(2,team); Reload();
                Require(TeamStateRepository.Read(team).paused,"load or upgrade reset pause");
                StoreStation.Day=14; Require(!Call().IsChoiceEnabledAt(index),"resume unlocked early");
                StoreStation.Day=15; SelectPhone(Call(),index);
                Require(TeamStateRepository.Read(team).nextDay==16,"resume not next day");
                Require(Visit(team,16).wholesaleDiscount==-15 && Stock.Count==12,"wrong upgraded stock/renewed special");
                Require(TeamStateRepository.Read(TeamDefinitions.Bottle).nextDay==-1,"changed existing wine team");
            });
        }
        Check("native resource icon aliases are scoped to new services and cleanup leaves original sprites intact",()=>
        {
            var dictionary=SpriteDict.Instance.spriteDictionary;
            var existing=new object();dictionary["native-resource-sentinel"]=existing;
            NetworkRegistration.Register();
            foreach(var team in routes)
            {
                Require((string)dictionary[team.IconKey]==team.NativeAtlas+"/"+team.NativeSprite,"wrong native icon");
                for(var level=1;level<=3;level++)
                    Require(ModHelper.Upgrades[team.UpgradeId(level)].IconKey==team.IconKey,"upgrade points to missing art");
            }
            NetworkRegistration.RemoveRuntimeIcons();
            Require(routes.All(t=>!dictionary.ContainsKey(t.IconKey)),"own alias leaked");
            Require(ReferenceEquals(existing,dictionary["native-resource-sentinel"]),"removed another sprite");
            NetworkRegistration.Register();
        });
        Check("existing released route IDs remain unchanged and four new contracts never share state",()=>
        {
            var expected=new[]{"printer","metal","electronic","ore","bottle","glass","wire","beer_bottle","screws","gun_parts"};
            Require(TeamDefinitions.All.Select(t=>t.Key).SequenceEqual(expected),"existing row order moved");
            Require(TeamDefinitions.All.Select(t=>t.StateKey).Distinct().Count()==10,"state keys collide");
            Require(TeamDefinitions.Crated.Count==5 && routes.All(t=>t.LooseOnly),"new crate or changed old cargo model");
            Require(TeamDefinitions.Glass.MaterialId=="glass_shard" && TeamDefinitions.Wire.MaterialId=="wire"
                && TeamDefinitions.BeerBottle.MaterialId=="empty_beer_bottle" && TeamDefinitions.Screws.MaterialId=="nuts_metal","wrong original resource IDs");
            foreach(var team in routes) Require(team.Cost(1)==200 && team.Cost(2)==300 && team.Cost(3)==450,"premium prices used");
        });
    }
}
