using UnityEngine.EventSystems;

public sealed class UI_CommandInputView : UI_CommandHitArea, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private CommandInputPresenter _presenter;
    public void Bind(CommandInputPresenter presenter) => _presenter = presenter;
    public void OnPointerDown(PointerEventData e) => _presenter.OnPointerDown(e.pointerId, e.position);
    public void OnDrag(PointerEventData e) => _presenter.OnPointerMoved(e.pointerId, e.position);
    public void OnPointerUp(PointerEventData e) => _presenter.OnPointerUp(e.pointerId, e.position);
}
