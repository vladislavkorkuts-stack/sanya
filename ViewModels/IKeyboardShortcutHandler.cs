namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Интерфейс для обработки горячих клавиш на уровне страницы.
/// </summary>
public interface IKeyboardShortcutHandler
{
    Task HandleNewAsync();
    Task HandleSaveAsync();
    Task HandleSearchAsync();
    Task HandleDeleteAsync();
}
