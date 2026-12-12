using UnityEngine;
using UnityEngine.EventSystems;

namespace LastTrainGame
{
    public sealed class TrainHoldArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public LastTrain game;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (game) game.HoldPressed();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (game) game.HoldReleased();
        }
    }
}
