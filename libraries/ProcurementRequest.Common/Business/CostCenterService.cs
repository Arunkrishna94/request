using Microsoft.EntityFrameworkCore;
using ProcurementRequest.Common;
using ProcurementRequest.Common.Business;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;

namespace ProcurementRequest.Common.Business
{
    /// <summary>
    /// Service class for managing CostCenter entities
    /// </summary>
    public static class CostCenterService
    {
        /// <summary>
        /// Gets all cost centers for a specific plant
        /// </summary>
        /// <param name="plantId">The ID of the plant to filter by</param>
        /// <returns>A list of cost centers for the specified plant</returns>
        public static async Task<List<CostCenter>> GetCostCentersByPlantAsync(int plantId)
        {
            // Security: Input validation to prevent SQL injection
            if (plantId <= 0)
            {
                throw new ArgumentException("Invalid plant ID", nameof(plantId));
            }

          
            using (var context = new ProcurementRequestContext())
            {
                // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                return await context.CostCenters
                    .AsNoTracking()
                    .Where(cc => cc.PlantID == plantId )
                    .OrderBy(cc => cc.Description)
                    .ToListAsync()
                    .ConfigureAwait(false);
            }
           
        }


        /// <summary>
        /// Checks if a SAP code already exists for active cost centers in the same plant
        /// </summary>
        /// <param name="sapCode">The SAP code to check</param>
        /// <param name="plantId">The plant ID</param>
        /// <param name="excludeCostCenterId">Optional cost center ID to exclude from the check (for updates)</param>
        /// <returns>True if the SAP code exists, false otherwise</returns>
        public static async Task<bool> IsSapCodeDuplicateAsync(string sapCode, int plantId, int? excludeCostCenterId = null)
        {
            // Security: Input validation to prevent SQL injection
            if (string.IsNullOrWhiteSpace(sapCode))
            {
                throw new ArgumentException("SAP code cannot be empty", nameof(sapCode));
            }

            if (plantId <= 0)
            {
                throw new ArgumentException("Invalid plant ID", nameof(plantId));
            }

           
            using (var context = new ProcurementRequestContext())
            {
                // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                var query = context.CostCenters
                    .AsNoTracking()
                    .Where(cc => cc.PlantID == plantId && cc.Active == true && cc.SAPCode == sapCode);

                if (excludeCostCenterId.HasValue)
                {
                    query = query.Where(cc => cc.ID != excludeCostCenterId.Value);
                }

                return await query.AnyAsync().ConfigureAwait(false);
            }
           
        }

        /// <summary>
        /// Creates a new cost center
        /// </summary>
        /// <param name="costCenter">The cost center to create</param>
        /// <returns>The created cost center with its new ID</returns>
        public static async Task<CostCenter> CreateCostCenterAsync(CostCenter costCenter)
        {
            // Security: Input validation
            if (costCenter == null)
            {
                throw new ArgumentNullException(nameof(costCenter));
            }

            if (string.IsNullOrWhiteSpace(costCenter.SAPCode))
            {
                throw new ArgumentException("SAP code is required", nameof(costCenter));
            }

            if (costCenter.Active == true && costCenter.OwnerGUID == null)
            {
                throw new ArgumentException("Owner is required for active cost centers", nameof(costCenter));
            }

          
            // Check for duplicate SAP code
            if (await IsSapCodeDuplicateAsync(costCenter.SAPCode, costCenter.PlantID.Value))
            {
                throw new InvalidOperationException($"A cost center with SAP code '{costCenter.SAPCode}' already exists in this plant.");
            }

            using (var context = new ProcurementRequestContext())
            {
                context.CostCenters.Add(costCenter);
                await context.SaveChangesAsync().ConfigureAwait(false);
                return costCenter;
            }
        }

        /// <summary>
        /// Updates an existing cost center
        /// </summary>
        /// <param name="costCenter">The cost center to update</param>
        /// <returns>True if the update was successful, false otherwise</returns>
        public static async Task<bool> UpdateCostCenterAsync(CostCenter costCenter)
        {
            // Security: Input validation
            if (costCenter == null)
            {
                throw new ArgumentNullException(nameof(costCenter));
            }

            if (costCenter.ID <= 0)
            {
                throw new ArgumentException("Invalid cost center ID", nameof(costCenter));
            }

            if (string.IsNullOrWhiteSpace(costCenter.SAPCode))
            {
                throw new ArgumentException("SAP code is required", nameof(costCenter));
            }

            if (costCenter.Active == true && costCenter.OwnerGUID == null)
            {
                throw new ArgumentException("Owner is required for active cost centers", nameof(costCenter));
            }

            try
            {
                // Check for duplicate SAP code
                if (await IsSapCodeDuplicateAsync(costCenter.SAPCode, costCenter.PlantID.Value, costCenter.ID))
                {
                    throw new InvalidOperationException($"A cost center with SAP code '{costCenter.SAPCode}' already exists in this plant.");
                }

                using (var context = new ProcurementRequestContext())
                {
                    var existingCostCenter = await context.CostCenters.FindAsync(costCenter.ID);
                    if (existingCostCenter == null)
                    {
                        return false;
                    }

                    // Update properties
                    existingCostCenter.SAPCode = costCenter.SAPCode;
                    existingCostCenter.Description = costCenter.Description;
                    existingCostCenter.OwnerUserName = costCenter.OwnerUserName;
                    existingCostCenter.OwnerGUID = costCenter.OwnerGUID;
                    existingCostCenter.PlantID = costCenter.PlantID;
                    existingCostCenter.Active = costCenter.Active;

                    await context.SaveChangesAsync().ConfigureAwait(false);
                    return true;
                }
            }
            catch (InvalidOperationException)
            {
                // Re-throw business logic exceptions
                throw;
            }
            catch (Exception ex)
            {
                // Security: Log the exception but don't expose sensitive details to the caller
                Console.WriteLine($"Error updating cost center: {ex.Message}");
                throw new RequestNotFoundException("An error occurred while updating the cost center. Please try again later.");
            }
        }

        /// <summary>
        /// Deactivates a cost center
        /// </summary>
        /// <param name="id">The ID of the cost center to deactivate</param>
        /// <returns>True if the deactivation was successful, false otherwise</returns>
        public static async Task<bool> DeactivateCostCenterAsync(int id)
        {
            // Security: Input validation
            if (id <= 0)
            {
                throw new ArgumentException("Invalid cost center ID", nameof(id));
            }

           
            using (var context = new ProcurementRequestContext())
            {
                var costCenter = await context.CostCenters.FindAsync(id);
                if (costCenter == null)
                {
                    return false;
                }

                costCenter.Active = false;
                await context.SaveChangesAsync().ConfigureAwait(false);
                return true;
            }
           
            
        }
    }
}
