environment = "prod"
location = "eastus"
system_name = "triagetrack"
app_name = "web"
app_plan_tier = "Basic"
app_plan_size = "B1"
use_shared_app_plan = true
shared_app_plan_resource_name = "plan-cmsc-eds-003-prod"
shared_app_plan_resource_group_name = "rg-eds-shared-plan-prod"
loganalytics_workspace_id = "/subscriptions/1aac0f28-bfd7-43f1-bca4-35d421d6824c/resourcegroups/rg-eds-shared-core-prod/providers/microsoft.operationalinsights/workspaces/log-eds-shared-prod"
app_config_name = "appconfig-cmsc-eds-prod"
app_config_resourcegroup_name = "rg-eds-shared-core-prod"
#appservice_custom_hostname = "AdhocShipping.commscope.com"
create_appservice_role_assignments = true
dotnet_framework_version = "v6.0"
always_on = "true"
arr_effinity = "true"
tags = {
    
    CreatedBy = "Web Ops"
    BusinessUnit = "CommScope"
    CostCenter = "855210"
    Environment = "Production"
    FunctionalBusinessArea = "Quality"
    CriticalityTier = "Tier 3 - Standard"
    TargetAudience = "Employees"
    DeploymentType = "Terraform"
    Systemname = "TriageandSpecialTracking"
    ExpiryDate = "24*7"
}
hybridconnections = [
  
]
ip_restriction_network_access = [
    #{
    #    name       = "Deny all access"
    #    ip_address = "0.0.0.0/0"
    #    action     = "Deny"
    #    priority   = 1000
    #    service_tag   = null
    #    virtual_network_subnet_id   = null
    #}
]
scmip_restriction_network_access = [ 
    #{
    #    name       = "Allow all access"
    #    ip_address = "Any"
    #    action     = "Allow"
    #    priority   = 2000
    #    service_tag   = null
    #    virtual_network_subnet_id   = null
    #},
]
public_network_access_flag = "Enabled"
ip_access_flag = "Deny"
scmip_access_flag = "Allow"
vnet_outbound_connections= [
   {
       subscription_id = "1aac0f28-bfd7-43f1-bca4-35d421d6824c"
       resourcegroup_name = "rg-eds-shared-core-prod"
       vnet_name = "vnet-eds-web-001-prod"
       subnet_name = "snet-eds-web-008-prod"       
   }
]