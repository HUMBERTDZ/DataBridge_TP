using DataBridge.Data.Entities;
using DataBridge.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DataBridge_TP;

public partial class MainPage : ContentPage
{
    private readonly IDbContextFactory<DataBridgeContext> _factory;

    public MainPage(IDbContextFactory<DataBridgeContext> factory)
    {
        InitializeComponent();
        _factory = factory;
    }

    private async void OnProbarConexionClicked(
        object sender, EventArgs e)
    {
        BtnConexion.IsEnabled = false;
        LblResultado.Text = "Conectando a SQL Server...";

        try
        {
            await using var db =
                await _factory.CreateDbContextAsync();

            int total = await db.Set<Proveedores>()
                .CountAsync();

            LblResultado.Text =
                $"Conexión correcta.\n" +
                $"Proveedores registrados: {total}";
        }
        catch (Exception ex)
        {
            LblResultado.Text =
                $"Error de conexión:\n{ex.GetBaseException().Message}";
        }
        finally
        {
            BtnConexion.IsEnabled = true;
        }
    }
}