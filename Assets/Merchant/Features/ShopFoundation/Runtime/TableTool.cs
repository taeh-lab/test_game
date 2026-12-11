namespace Merchant.Features.ShopFoundation
{
    public abstract class TableTool:TableActor
    {
        public abstract void Preview(string itemId);
        public abstract void Apply(string itemId);
        public virtual void RefreshData(){}
    }
}
