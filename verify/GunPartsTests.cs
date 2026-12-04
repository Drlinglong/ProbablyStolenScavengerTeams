using System;
using System.Linq;
using ScavengerTeams;

internal static partial class RegressionTests
{
    private static void RunGunPartsTests()
    {
        Check("gun crate costs six native parts and cannot invoke one-part repair or assembly actions",()=>
        {
            var crate=CrateItems.Create(TeamDefinitions.GunParts);
            Require(crate.unitValue==150 && crate.shape.width==3 && crate.shape.height==3,"wrong crate value/size");
            Require(crate.IsTag("CAN_USE_ON_NON_OWNED_TAG") && crate.IsTag("GUN_PART_FACTORY_TAG"),"lost original tags");
            Require(!crate.maySelectSlotItemFunc(crate,null,null) && !crate.canSelectSlotItemFunc(crate,null,null),"crate selectable as a part");
            Require(!crate.mayThisTargetItemFunc(crate,crate) && !crate.canThisTargetItemFunc(crate,crate)
                && crate.onThisTargetItemFunc==null,"whole crate could be consumed as one part");
            var inv=EmporiumEntry.Instance.invElement;
            GraphUtils.TryAcceptAll(inv,crate);UnpackController.Open(crate);
            Require(inv.Items.Count==6 && inv.Items.All(p=>p.identifier=="gun_part" && p.unitValue==25
                && p.shape.width==3 && p.shape.height==2 && p.onThisTargetItemFunc!=null
                && p.canSelectSlotItemFunc(p,null,null)),"unpacked parts lost native behavior");
        });
        Check("gun crate unpack rolls back all staged parts on insufficient storage and retries cleanly",()=>
        {
            var crate=CrateItems.Create(TeamDefinitions.GunParts);var inv=EmporiumEntry.Instance.invElement;
            GraphUtils.TryAcceptAll(inv,crate);inv.Capacity=44;
            EmporiumEntry.Instance.backInvinvElement.Capacity=0;
            UnpackController.Open(crate);
            Require(inv.Items.Count==1 && inv.Items[0]==crate && crate.unitCount==1,"failed opening lost crate or leaked parts");
            inv.Capacity=45;UnpackController.Open(crate);
            Require(inv.Items.Count==6 && inv.Items.All(p=>p.identifier=="gun_part"),"retry failed");
        });
        Check("gun team keeps its premium prices, upgrade schedule and first-discount state across phone suspension",()=>
        {
            var team=TeamDefinitions.GunParts;
            Require(team.Cost(1)==250 && team.Cost(2)==350 && team.Cost(3)==500,"wrong premium prices");
            BuyThrough(team,2);var first=Visit(team,11);first.OnDismiss();
            StoreStation.Day=12;var index=TeamDefinitions.All.ToList().IndexOf(team);
            SelectPhone(Call(),index);BuyUpgrade(3,team);Reload();
            StoreStation.Day=15;SelectPhone(Call(),index);
            var next=Visit(team,16);
            Require(next.wholesaleDiscount==-15 && Stock.Count(i=>i.identifier==team.CrateId)==3
                && Stock.Count(i=>i.identifier=="junk")==6,"wrong resumed cargo or renewed first special");
            Require(TeamStateRepository.Read(TeamDefinitions.Electronic).nextDay==-1,"changed electronic route");
        });
    }
}
