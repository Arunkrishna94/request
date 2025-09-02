variable "environment" {
  type        = string
  description = "(required) environment"
}
variable "location" {
  type        = string
  description = "(required) location"
}
variable "system_name" {
  type        = string
  description = "(required) system_name"
}
variable "app_name" {
  type        = string
  description = "(required) app_name"
}
variable "app_plan_tier" {
  type        = string
  description = "(required) app_plan_tier"
}
variable "app_plan_size" {
  type        = string
  description = "(required) app_plan_size"
}
variable "use_shared_app_plan" {
  type        = bool
  description = "(required) use_shared_app_plan"
}
variable "shared_app_plan_resource_name" {
  type        = string
  description = "(optional) shared_app_plan_resource_name"
}
variable "shared_app_plan_resource_group_name" {
  type        = string
  description = "(optional) shared_app_plan_resource_group_name"
}
variable "loganalytics_workspace_id" {
  type        = string
  description = "(required) loganalytics_workspace_id"
}
variable "hybridconnections" {
  type        = list(object({ subscription_id = string, resourcegroup_name = string, relay_name = string, name = string, host = string, port = string }))
  default     = []
  description = "The app service hybridconnections that will be created"
}
variable "app_config_name" {
  type        = string
  description = "(optional) app_config_name"
}
variable "app_config_resourcegroup_name" {
  type        = string
  description = "(optional) app_config_resourcegroup_name"
}
variable "create_appservice_role_assignments" {
  type        = bool
  description = "(optional) create_appservice_role_assignments"
  default     = false
}
variable "appservice_custom_hostname" {
  type        = string
  description = "(optional) appservice_custom_hostname"
  default     = null
}
variable "tags" {
  type        = map(string)
  description = "(optional) tags"
  default     = {}
}
variable "ip_restriction_network_access" {
  type        = list(object({ name = string, ip_address = string,action= string,priority = number, service_tag=string, virtual_network_subnet_id =string  })) 
  description = "(optional) ip_restriction_network_access. The IP restrict or allow traffic from."
  default     = []
}
variable "scmip_restriction_network_access" {
  type        = list(object({ name = string, ip_address = string,action= string,priority = number, service_tag=string, virtual_network_subnet_id =string  })) 
  description = "(optional) ip_restriction_network_access. The SCM IP restrict or allow traffic from."
  default     = []
}
variable "public_network_access_flag" {
  type        = string
  description = "(optional) enable public network access"
  default     = "Enabled"
}
variable "ip_access_flag" {
  type        = string
  description = "(optional) enable main site ip access"
  default     = "Allow"
}
variable "scmip_access_flag" {
  type        = string
  description = "(optional) enable advance site scm ip access"
  default     = "Allow"
}
variable "dotnet_framework_version" {
  type        = string
  description = "(required) dotnet_framework_version"
  default     = "v4.0"
}
variable "arr_effinity" {
  type        = string
  description = "(optional) enable arr affinity"
  default     = "true"
}
variable "always_on"{
  type          = string
  description   = "always on for prod apps"
  default       = true
}
variable "vnet_outbound_connections" {
  type        = list(object({ subscription_id = string, resourcegroup_name = string, vnet_name = string, subnet_name = string}))
  default     = []
  description = "The app service outbound vnet connections that will be created"
}