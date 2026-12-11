using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public abstract class TableActor:MonoBehaviour
    {
        public ShopApplication app;public RectTransform Rect=>(RectTransform)transform;
        public bool Contains(Vector2 p)=>gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(Rect,p,null);
        protected Vector2 Point(Vector2 p){RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)app.table.canvas.transform,p,null,out var v);return v;}
        public abstract void Down(Vector2 p);public abstract void Move(Vector2 p);public abstract void Up(Vector2 p);public abstract void Cancel();
    }

}
