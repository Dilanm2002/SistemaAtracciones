using SocioMobileApp.ViewModels;

namespace SocioMobileApp.Views;

public partial class VoucherQrPage : ContentPage
{
    public VoucherQrPage(VoucherViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
