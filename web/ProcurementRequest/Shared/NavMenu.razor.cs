using ProcurementRequest.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Threading.Tasks;


namespace ProcurementRequest.Shared
{
    public partial class NavMenu
    {


        [CascadingParameter]
        private AppUser AppUser { get; set; } = null!;

        [CascadingParameter]
        private AppUserStateProvider AppUserStateProvider { get; set; } = null!;


        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

       

        private string showMenu = "display:none;";

       

        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();


            if (AppUser != null && AppUser.IsAdminUser)
            {
                showMenu = "display:block;";
            }
        }
    }
}