using ProcurementRequest.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using System;
using System.Collections.Generic;
using ProcurementRequest.Common.Business;
using Microsoft.AspNetCore.WebUtilities;

namespace ProcurementRequest.Pages
{
    public partial class AccessDenied
    {
 
        [Inject]
        private NavigationManager NavigationManager { get; set; }
        private bool showHomeLink1 = true;
        protected override void OnInitialized()
        {
            Uri uri = NavigationManager.ToAbsoluteUri(NavigationManager.Uri);
            if (QueryHelpers.ParseQuery(uri.Query).TryGetValue("type", out var _Type))
            {
                if (_Type == "blank")
                    showHomeLink1 = false;
            }
             
        }
    }
}
