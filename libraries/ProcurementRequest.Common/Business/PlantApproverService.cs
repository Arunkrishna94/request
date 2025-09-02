using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProcurementRequest.Common.Business
{
    /// <summary>
    /// Service class for managing PlantApprover entities
    /// </summary>
    public static class PlantApproverService
    {
        /// <summary>
        /// Gets all approvers for a specific plant
        /// </summary>
        /// <param name="plantId">The ID of the plant to filter by</param>
        /// <returns>A list of approvers for the specified plant</returns>
        public static async Task<List<PlantApprover>> GetApproversByPlantAsync(int plantId)
        {
            // Security: Input validation to prevent SQL injection
            if (plantId <= 0)
            {
                throw new ArgumentException("Invalid plant ID", nameof(plantId));
            }

          
            using (var context = new ProcurementRequestContext())
            {
                // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                return await context.PlantApprovers
                    .AsNoTracking()
                    .Include(pa => pa.ApprovalType) // Include the related ApprovalType entity
                    .Where(pa => pa.PlantID == plantId)
                    .OrderBy(pa => pa.ApprovalTypeID)
                    .ThenBy(pa => pa.ApproverName)
                    .ToListAsync()
                    .ConfigureAwait(false);
            }
        }


        public static async Task<string> FindNullPlantGroupControllerAsync()
        {
            string nullPlantGroupControllerName = string.Empty;
            try
            {
                using (var context = new ProcurementRequestContext())
                {

                    var nullPlantGroupController = await context.PlantApprovers
                        .AsNoTracking()
                        .Include(pa => pa.ApprovalType)
                        .Where(pa => pa.PlantID == null && pa.ApprovalTypeID == Constants.ApprovalTypeTopLevel)
                        .FirstOrDefaultAsync();

                    if (nullPlantGroupController != null)
                    {
                        nullPlantGroupControllerName = nullPlantGroupController.ApproverName;
                    }
                    else
                    {
                        nullPlantGroupControllerName = string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
              
                Console.WriteLine($"Error finding null plant group controller: {ex.Message}");
                nullPlantGroupControllerName = string.Empty;
            }

            return nullPlantGroupControllerName;
        }

   

        /// <summary>
        /// Gets all approval types
        /// </summary>
        /// <returns>A list of all approval types</returns>
        public static async Task<List<ApprovalType>> GetAllApprovalTypesAsync()
        {
         
                using (var context = new ProcurementRequestContext())
                {
                    // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                    return await context.ApprovalTypes
                        .AsNoTracking().Where(at=>at.ID != Constants.ApprovalTypeBuyer && at.ID != Constants.ApprovalTypeCostCenterOwner)
                        .OrderBy(at => at.ID)
                        .ToListAsync()
                        .ConfigureAwait(false);
                }
          
        }

        /// <summary>
        /// Checks if an approver already exists for a plant and approval type
        /// </summary>
        /// <param name="approverGuid">The GUID of the approver</param>
        /// <param name="plantId">The plant ID</param>
        /// <param name="approvalTypeId">The approval type ID</param>
        /// <param name="excludeApproverId">Optional approver ID to exclude from the check</param>
        /// <returns>True if the approver exists, false otherwise</returns>
        public static async Task<bool> IsApproverDuplicateAsync(Guid? approverGuid, int plantId, int approvalTypeId, int? excludeApproverId = null)
        {
            // Security: Input validation to prevent SQL injection
            if (approverGuid == null)
            {
                throw new ArgumentNullException(nameof(approverGuid), "Approver GUID cannot be null");
            }

            if (plantId <= 0)
            {
                throw new ArgumentException("Invalid plant ID", nameof(plantId));
            }

            if (approvalTypeId <= 0)
            {
                throw new ArgumentException("Invalid approval type ID", nameof(approvalTypeId));
            }

          
            using (var context = new ProcurementRequestContext())
            {
                // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                var query = context.PlantApprovers
                    .AsNoTracking()
                    .Where(pa => pa.PlantID == plantId && 
                                    pa.ApprovalTypeID == approvalTypeId && 
                                    pa.ApproverGUID == approverGuid);

                if (excludeApproverId.HasValue)
                {
                    query = query.Where(pa => pa.ID != excludeApproverId.Value);
                }

                return await query.AnyAsync().ConfigureAwait(false);
            }
           
        }

        /// <summary>
        /// Creates a new plant approver
        /// </summary>
        /// <param name="plantApprover">The plant approver to create</param>
        /// <returns>The created plant approver with its new ID</returns>
        public static async Task<PlantApprover> CreatePlantApproverAsync(PlantApprover plantApprover)
        {
            // Security: Input validation
            if (plantApprover == null)
            {
                throw new ArgumentNullException(nameof(plantApprover));
            }

            if (plantApprover.ApproverGUID == null)
            {
                throw new ArgumentException("Approver GUID is required", nameof(plantApprover));
            }

            if (string.IsNullOrWhiteSpace(plantApprover.ApproverName))
            {
                throw new ArgumentException("Approver name is required", nameof(plantApprover));
            }

            if (!plantApprover.ApprovalTypeID.HasValue || plantApprover.ApprovalTypeID <= 0)
            {
                throw new ArgumentException("Valid approval type ID is required", nameof(plantApprover));
            }

            if (!plantApprover.PlantID.HasValue || plantApprover.PlantID <= 0)
            {
                throw new ArgumentException("Valid plant ID is required", nameof(plantApprover));
            }

         
            // Check for duplicate approver
            if (await IsApproverDuplicateAsync(plantApprover.ApproverGUID, plantApprover.PlantID.Value, plantApprover.ApprovalTypeID.Value))
            {
                throw new InvalidOperationException($"An approver with the same GUID already exists for this plant and approval type.");
            }

            using (var context = new ProcurementRequestContext())
            {
                context.PlantApprovers.Add(plantApprover);
                await context.SaveChangesAsync().ConfigureAwait(false);
                return plantApprover;
            }
          
        }

        /// <summary>
        /// Deletes a plant approver
        /// </summary>
        /// <param name="id">The ID of the plant approver to delete</param>
        /// <returns>True if the deletion was successful, false otherwise</returns>
        public static async Task<bool> DeletePlantApproverAsync(int id)
        {
            // Security: Input validation
            if (id <= 0)
            {
                throw new ArgumentException("Invalid plant approver ID", nameof(id));
            }

           
            using (var context = new ProcurementRequestContext())
            {
                var plantApprover = await context.PlantApprovers.FindAsync(id);
                if (plantApprover == null)
                {
                    return false;
                }

                context.PlantApprovers.Remove(plantApprover);
                await context.SaveChangesAsync().ConfigureAwait(false);
                return true;
            }
           
        }
    }
}
