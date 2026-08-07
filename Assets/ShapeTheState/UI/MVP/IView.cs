namespace ShapeTheState.UI;

public interface IView<TData>
{
    void Show(TData data);
    void Hide();
}
