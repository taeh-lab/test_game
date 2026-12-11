using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class TableInputRouter:MonoBehaviour
    {
        public ShopApplication app;public TableActor[] tools;TableActor held;
        public bool Holding(TableActor actor)=>held==actor;
        void Update()
        {
            if(!app||!app.TableEnabled)return;var m=Mouse.current;if(m==null)return;Vector2 p=m.position.ReadValue();
            if(m.leftButton.wasPressedThisFrame){held=app.table.Actors.Concat(tools).Where(a=>a&&a.Contains(p)).OrderByDescending(a=>a.Rect.GetSiblingIndex()).FirstOrDefault();if(held)held.Down(p);}
            if(held&&m.leftButton.isPressed)held.Move(p);
            if(held&&m.leftButton.wasReleasedThisFrame){var actor=held;actor.Up(p);held=null;app.Refresh();}
        }
        public void Cancel(){if(held)held.Cancel();held=null;}
        void OnApplicationFocus(bool focus){if(!focus&&app){Cancel();app.Session?.Inventory.Cancel();app.zoom.Hide();app.Refresh();}}
    }
}
