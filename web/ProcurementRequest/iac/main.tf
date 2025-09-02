terraform {
  backend "azurerm" {
    # resource_group_name  = "rg-terraform-dev"
    # storage_account_name = "stabterraformdev"
    # container_name       = "stdappsvc-web"
    # key                  = "terraform.tfstate"
  }
}
locals {
  required_tags = {
    ExpiryDate     = "24*7"
  }
  mergedTags = merge(var.tags, local.required_tags)
}
module "standard_app_service" {

  #source = "git::https://CommScopeIT@commscopeit.visualstudio.com/CXT%20-%20Internal%20and%20External/_git/Core.Terraform//modules/standard-appservice?ref=0.9.2"
  source = "git::https://CommScopeIT@commscopeit.visualstudio.com/CXT%20-%20Internal%20and%20External/_git/Core.Terraform//modules/standard-appservice"
  #source = "../../Core.Terraform/modules/standard-appservice"

  environment                         = var.environment
  location                            = var.location
  system_name                         = var.system_name
  app_name                            = var.app_name
  app_plan_tier                       = var.app_plan_tier
  app_plan_size                       = var.app_plan_size
  use_shared_app_plan                 = var.use_shared_app_plan
  shared_app_plan_resource_group_name = var.shared_app_plan_resource_group_name
  shared_app_plan_resource_name       = var.shared_app_plan_resource_name
  loganalytics_workspace_id			  = var.loganalytics_workspace_id
  hybridconnections                   = var.hybridconnections
  appservice_custom_hostname          = var.appservice_custom_hostname
  app_config_name					  = var.app_config_name
  app_config_resourcegroup_name		  = var.app_config_resourcegroup_name
  create_appservice_role_assignments  = var.create_appservice_role_assignments
  tags                                = local.mergedTags
  ip_restriction_network_access       = var.ip_restriction_network_access
  scmip_restriction_network_access    = var.scmip_restriction_network_access
  #public_network_access_flag          = var.public_network_access_flag
  #ip_access_flag                      = var.ip_access_flag
  #scmip_access_flag                   = var.scmip_access_flag
  depends_on = []
}
module "network-access" {

  source = "git::https://CommScopeIT@commscopeit.visualstudio.com/CXT%20-%20Internal%20and%20External/_git/Core.Terraform//modules/network-access"
  
  appservice_rg_name                     = module.standard_app_service.appservice_rg_name
  appservice_name                     = module.standard_app_service.appservice_name
  public_network_access_flag          = var.public_network_access_flag
  ip_access_flag                      = var.ip_access_flag
  scmip_access_flag                   = var.scmip_access_flag
  depends_on = [module.standard_app_service]
  }
 module "vnet-outbound-access" {

  source = "git::https://CommScopeIT@commscopeit.visualstudio.com/CXT%20-%20Internal%20and%20External/_git/Core.Terraform//modules/vnet-outbound"
  
  appservice_rg_name                  = module.standard_app_service.appservice_rg_name
  appservice_name                     = module.standard_app_service.appservice_name
  vnet_outbound_connections           = var.vnet_outbound_connections
  depends_on = [module.network-access]
  }
