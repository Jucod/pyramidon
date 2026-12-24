using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Pyramidon
{
    /// <summary>Crée le canevas et tous les écrans, dans le bon ordre d'empilement.</summary>
    public class UiRoot : MonoBehaviour
    {
        public void Build(Game g)
        {
            var c = new GameObject("Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            c.transform.SetParent(transform, false);
            c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var s = c.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            g.hud = gameObject.AddComponent<HudUI>(); g.hud.Build(c.transform);
            g.touch = gameObject.AddComponent<TouchUI>(); g.touch.Build(c.transform);
            g.bubble = gameObject.AddComponent<BubbleUI>(); g.bubble.Build(c.transform);
            g.puzzle = gameObject.AddComponent<PuzzleUI>(); g.puzzle.Build(c.transform);
            g.board = gameObject.AddComponent<BoardUI>(); g.board.Build(c.transform);
            g.records = gameObject.AddComponent<RecordUI>(); g.records.Build(c.transform);
            g.reward = gameObject.AddComponent<RewardUI>(); g.reward.Build(c.transform);
            g.shop = gameObject.AddComponent<ShopUI>(); g.shop.Build(c.transform);
            g.map = gameObject.AddComponent<MapUI>(); g.map.Build(c.transform);
            g.screen = gameObject.AddComponent<ScreenUI>(); g.screen.Build(c.transform);

            if (!EventSystem.current)
                new GameObject("Evenements", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform, false);
        }
    }
}
