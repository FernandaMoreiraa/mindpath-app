// MindPath.Mobile — DailyAdviceView.xaml.cs
// Code-behind para a tela da Jornada de Evolução Diária

using MindPath.Mobile.ViewModels;

namespace MindPath.Mobile.Views;

public partial class DailyAdviceView : ContentPage
{
    public DailyAdviceView(DailyAdviceViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
