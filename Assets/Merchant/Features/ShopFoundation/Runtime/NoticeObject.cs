using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    public sealed class NoticeObject:TableActor
    {
        public override void Down(Vector2 p){}
        public override void Move(Vector2 p){}
        public override void Up(Vector2 p){if(Contains(p))app.identity.OpenPoster();}
        public override void Cancel(){}
    }
}
