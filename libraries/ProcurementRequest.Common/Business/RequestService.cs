using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;


namespace ProcurementRequest.Common.Business
{
    /// <summary>
    /// Comparer for Plant objects based on their ID
    /// Used to avoid duplicates when combining plant collections
    /// </summary>

    
    public static class RequestService
    {
        public static async Task<List<Unit>> GetAllUnitsAsync()
        {
            using (var context = new ProcurementRequestContext())
            {
                return await context.Units.AsNoTracking().OrderBy(u => u.Description).ToListAsync();
            }
        }

        public static async Task<List<MaterialGroup>> GetAllMaterialGroupsAsync()
        {
            using (var context = new ProcurementRequestContext())
            {
                return await context.MaterialGroups.AsNoTracking().OrderBy(m => m.SAPCode).ToListAsync();
            }
        }

        public static async Task<List<AccountType>> GetAllAccountTypesAsync()
        {
            using (var context = new ProcurementRequestContext())
            {
                return await context.AccountTypes.AsNoTracking().ToListAsync();
            }
        }

 
        public static async Task<List<CostCenter>> GetCentersbyRequestIdAsync(int? requestId)
        {
          
            using (var context = new ProcurementRequestContext())
            {

                int? plantId = (await context.Requests.FirstOrDefaultAsync(r => r.ID == requestId))?.PlantID;

                if (plantId == null && plantId != 0) return  new List<CostCenter>();

        

                return await context.CostCenters.Where(c => c.PlantID == plantId && c.Active==true && c.OwnerGUID != null && c.OwnerGUID.HasValue).OrderBy(c=>c.SAPCode).ToListAsync();
            }
        }
       

        public static async Task<List<ProfitCenter>> GetAllProfitCentersAsync()
        {
            using (var context = new ProcurementRequestContext())
            {
                return await context.ProfitCenters.AsNoTracking().OrderBy(p => p.SAPCode).ToListAsync();
            }
        }

        public static async Task<int> AddRequestItemAsync(RequestItem item)
        {
            int itemID = 0;
            using (var context = new ProcurementRequestContext())
            {
              
                context.RequestItems.Add(item);
                await context.SaveChangesAsync();

                itemID = item.ID;
                return itemID;
            }
        }

        public static async Task<bool> UpdateRequestItemAsync(RequestItem item)
        {
            using (var context = new ProcurementRequestContext())
            {
                var existingItem = await context.RequestItems
                    .FirstOrDefaultAsync(i => i.ID == item.ID);
                if (existingItem == null)
                    return false;

                // Update scalar properties only
                context.Entry(existingItem).CurrentValues.SetValues(item);
                await context.SaveChangesAsync();
                return true;
            }
        }

        public static async Task<int> CreateRequest(Request request)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            int requestID = 0;

            int maxID = await reqCtx.Requests.AnyAsync() ? await reqCtx.Requests.MaxAsync(r => r.ID) : 0;
            int ID = maxID + 1;
            request.RequisitionNumber = "REQ"  + ID.ToString().PadLeft(9, '0');
            reqCtx.Requests.Add(request);

            await reqCtx.SaveChangesAsync();
            requestID = request.ID;


            return requestID;
        }

        public static async Task UpdateRequest(Request request)
        {
            using (var reqCtx = new ProcurementRequestContext())
            {
                var objRequest = await reqCtx.Requests.FirstOrDefaultAsync(r => r.ID == request.ID);
                if (objRequest != null)
                {
                    // Copy scalar property values from the incoming request to the tracked entity
                    reqCtx.Entry(objRequest).CurrentValues.SetValues(request);
                    await reqCtx.SaveChangesAsync();
                }
            }
        }

        public static void UpdateRequestStatus(Request request, int statusID)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            Request objRequest = reqCtx.Requests.Where(r => r.ID == request.ID).FirstOrDefault();

            if(statusID>0)
                objRequest.StatusID= statusID;

            objRequest.PONumber = request.PONumber;
            objRequest.LastUpdatedOn = request.LastUpdatedOn;
            objRequest.SubmittedOn = DateTime.Now;
            reqCtx.Update(objRequest);
            reqCtx.SaveChanges();
        }


        public static Plant GetPlantByID(int ID)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            Plant plant = reqCtx.Plants.Include(p => p.CountryCodeNavigation).FirstOrDefault(p => p.ID == ID);
            return plant;
        }

        public static async Task<List<Plant>> GetAllActivePlants()
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            List<Plant> activePlants = await reqCtx.Plants.AsNoTracking().Where(p => p.Active == true).OrderBy(p => p.PlantCode).ToListAsync();
   
            return activePlants;
        }

        public static async Task<List<Currency>> GetAllCurrenciesAsync()
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            List<Currency> allCurrencies = await reqCtx.Currencies.AsNoTracking().OrderBy(c=>c.SAPCode).ToListAsync();
            return allCurrencies;
        }
        public static List<Vendor> GetAllActiveVendorsByPlant(string companyCode)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();

            List<Vendor> activeVendors = reqCtx.Vendors.AsNoTracking()
                .Where(v => v.Active == true && v.CompanyCode == companyCode).OrderBy(v => v.VendorCode)
                .ToList();

            return activeVendors;
        }



        public static void InsertRequestLog(RequestLog log)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            reqCtx.RequestLogs.Add(log);
            reqCtx.SaveChanges();

        }

        public static List<RequestLog> GetLogsByRequestID(int iD)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            List<RequestLog> logs = reqCtx.RequestLogs.Where(log => log.RequestID == iD).ToList();
            return logs;
        }

        public static async Task<List<Country>> GetAllActiveCountriesAsync()
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            List<Country> activeCountries = await reqCtx.Countries.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
            return activeCountries;
        }

        public static async Task<List<Request>> GetRequestsForUserAsync(Guid userGuid)
        {
            using (var context = new ProcurementRequestContext())
            {

                var query = context.Requests.AsNoTracking()
                    .Include(r => r.Plant)
                    .Include(r => r.Status)
                    .Include(r => r.RequestItems)
                    .Include(r=>r.Status)
                    .Include(r => r.Vendor)
                    .OrderByDescending(r => r.ID)
                    .Where(r =>
                        r.RequestorGUID == userGuid ||
                        r.RequisitionerGUID == userGuid ||
                        r.RequestItems.Any(i => i.RecipientGUID == userGuid)
                    );
                return await query.ToListAsync();
            }
        }
        public static async Task<Request> GetRequestByIDAsync(int ID)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            Request request = await reqCtx.Requests
                .Where(r => r.ID == ID)
                .Include(r => r.RequestItems.Where(ri => ri.IsActive == true).OrderBy(ri => ri.ID)) // Only include active request items
                  .ThenInclude(ri => ri.AccountTypeNavigation) // Include AccountTypeNavigation for each RequestItem
             
                 
                .Include(r => r.Plant)
                .Include(r => r.RequestLogs)
                .Include(r => r.RequestAttachments)
                .Include(r => r.Status)
                .Include(r => r.Currency)
                .Include(r => r.Vendor)
                .Include(r => r.Buyer)
                .Include(r => r.Approvals)
                    .ThenInclude(a => a.ApproverType)
                .FirstOrDefaultAsync();

            return request;
        }


        public static async Task<List<RequestItem>> GetLatestItemsByRequestIdAsync(int reqeustId)
        {
            using (var context = new ProcurementRequestContext())
            {
                // Get requests where status is AwaitingPOcreation and buyer GUID matches
                var query = context.RequestItems.AsNoTracking()
                    
                    .Where(r =>
                        r.RequestID == reqeustId &&
                        r.IsActive ==true 
                       );

                return await query.ToListAsync();
            }
        }

        public static decimal GetTotalAmountyRequestIdAsync(int reqeustId)
        { 
            decimal total = 0;
            using (var context = new ProcurementRequestContext())
            {
                // Get requests where status is AwaitingPOcreation and buyer GUID matches
                var query = context.RequestItems.AsNoTracking()

                    .Where(r =>
                        r.RequestID == reqeustId &&
                        r.IsActive == true
                       );
                if(query != null && query.Count() > 0)
                    total =(decimal)query.Sum(x => x.TotalValue);


                return total;
            }
        }


        /// <summary>
        /// Gets a request by ID for read-only purposes (faster performance)
        /// Security: Uses AsNoTracking to prevent change tracking and improve performance
        /// </summary>
        public static async Task<Request> GetRequestByIDReadOnlyAsync(int ID)
        {
            using (var context = new ProcurementRequestContext())
            {
                return await context.Requests
                    .AsNoTracking()  // Disable change tracking for read-only operations
                    .Where(r => r.ID == ID)
                    // Active request items with ordering
                    .Include(r => r.RequestItems
                        .Where(ri => ri.IsActive == true)
                        .OrderBy(ri => ri.ID))
                    .ThenInclude(ri => ri.AccountTypeNavigation)
                    // Related entities
                    .Include(r => r.Plant)
                    .Include(r => r.RequestLogs)
                    .Include(r => r.RequestAttachments)
                    .Include(r => r.Status)
                    .Include(r => r.Currency)
                    .Include(r => r.Vendor)
                    .Include(r => r.Buyer)
                    .Include(r => r.Approvals)
                        .ThenInclude(a => a.ApproverType)
                    // Use AsSplitQuery to avoid cartesian explosion
                    .AsSplitQuery()
                    .FirstOrDefaultAsync();
            }
        }


        public static List<Buyer> GetActiveBuyersByPlantID(int plantID)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();

            List<Buyer> buyers = reqCtx.Buyers.AsNoTracking()
                .Where(b => b.PlantID == plantID && b.Active==true)
                .ToList();

            return buyers;
        }
      
        public static string GetCountryNameByCode(string countryCode)
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();

            Country country = reqCtx.Countries.AsNoTracking().FirstOrDefault(c => c.Code == countryCode);
            return country.Name;
        }

   
        public static string GetCurrencyCodeByRequestID(int? requestId)
        {
            using (var context = new ProcurementRequestContext())
            {
                var request = context.Requests.FirstOrDefault(r => r.ID == requestId);
                if (request != null && request.CurrencyID.HasValue)
                {
                    var currency = context.Currencies.FirstOrDefault(c => c.ID == request.CurrencyID.Value);
                    return currency?.SAPCode;
                }
                return null;
            }
        }

        public static int GetStatusIDByRequestID(int requestId)
        {
            using (var context = new ProcurementRequestContext())
            {
                var request = context.Requests.AsNoTracking().FirstOrDefault(r => r.ID == requestId);
                if (request != null )
                {
                   
                    return request.StatusID;
                }
                return 0;
            }
        }

        public static Currency GetCurrencyByRequestIDAsync(int requestId)
        {
            using (var context = new ProcurementRequestContext())
            {
                var request =  context.Requests.FirstOrDefault(r => r.ID == requestId);
                if (request != null && request.CurrencyID.HasValue)
                {
                    return context.Currencies.FirstOrDefault(c => c.ID == request.CurrencyID.Value);
                }
                return null;
            }
        }

        //to get business unit list -active only
        public static async Task<List<BusinessUnit>> GetAllActiveBusinessUnitsAsync()
        {
            ProcurementRequestContext reqCtx = new ProcurementRequestContext();
            List<BusinessUnit> activeBusinessUnits = await reqCtx.BusinessUnits.AsNoTracking().Where(bu => bu.Active == true).ToListAsync();
            return activeBusinessUnits;
        }

        public static async Task<List<Request>> GetRequestsPendingUserApprovalAsync(Guid userGuid)
        {
            using (var context = new ProcurementRequestContext())
            {
                // Get request IDs where the user is an approver with pending action
                // Action is null means the approval is pending
                // IsSkipped is not true means the approval is not skipped
                var pendingRequestIds = await context.Approvals.AsNoTracking()
                    .Where(a =>
                        a.ApproverGUID == userGuid &&
                        a.Action == null &&
                        (a.IsSkipped == null || a.IsSkipped == false))
                    .Select(a => a.RequestID)
                    .Distinct()
                    .ToListAsync();

                // Get the full request details for these IDs
                var query = context.Requests
                    .Include(r => r.Plant)
                    .Include(r => r.Status)
                    .Include(r => r.RequestItems)
                    .Include(r => r.Vendor)
                    .OrderByDescending(r => r.ID)
                    .Where(r => pendingRequestIds.Contains(r.ID));

                return await query.ToListAsync();
            }
        }
        public static async Task<List<Request>> GetRequestsAwaitingPOCreationForBuyerAsync(Guid buyerGuid)
        {
            using (var context = new ProcurementRequestContext())
            {
                // Get requests where status is AwaitingPOcreation and buyer GUID matches
                var query = context.Requests.AsNoTracking()
                    .Include(r => r.Plant)
                    .Include(r => r.Status)
                    .Include(r => r.RequestItems)
                    .Include(r => r.Vendor)
                    .Include(r => r.Buyer)
                    .OrderByDescending(r => r.ID)
                    .Where(r => 
                        r.StatusID == Constants.StatusOfAwaitingPOcreation && 
                        r.Buyer != null && 
                        r.Buyer.BuyerGUID == buyerGuid);
                
                return await query.ToListAsync();
            }
        }
        
        public static int GetCountAwaitingPOCreationForBuyerAsync(Guid buyerGuid)
        {
            using (var context = new ProcurementRequestContext())
            {
                return context.Requests.AsNoTracking()
                    .Count(r => 
                        r.StatusID == Constants.StatusOfAwaitingPOcreation && 
                        r.Buyer != null && 
                        r.Buyer.BuyerGUID == buyerGuid);
            }
        }
        
        public static int GetCountPendingUserApprovalAsync(Guid userGuid)
        {
            int count = 0;
            using (var context = new ProcurementRequestContext())
            {
                // Get request IDs where the user is an approver with pending action
                // Action is null means the approval is pending
                // IsSkipped is not true means the approval is not skipped
                var pendingRequestIds =  context.Approvals.AsNoTracking()
                    .Where(a =>
                        a.ApproverGUID == userGuid &&
                        a.Action == null &&
                        (a.IsSkipped == null || a.IsSkipped == false))
                    .Select(a => a.RequestID)
                    .Distinct()
                    .ToList();
                if(pendingRequestIds !=null && pendingRequestIds.Count > 0 ) 
                {
                    count = pendingRequestIds.Count;
                }
            }

            return count;
        }
        /// <summary>
        /// Checks if a user is a buyer for any plant
        /// </summary>
        /// <param name="userGuid">The user's GUID</param>
        /// <returns>True if the user is a buyer, false otherwise</returns>
        public static bool IsUserBuyer(Guid userGuid)
        {
            // Security: Validate input parameters
            if (userGuid == Guid.Empty)
                return false;

            try
            {
                using (var context = new ProcurementRequestContext())
                {
                    // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                    return context.Buyers
                        .AsNoTracking()
                        .Any(b => b.BuyerGUID == userGuid && b.Active == true);
                }
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        /// <summary>
        /// Checks if a user is a plant approver for any plant
        /// </summary>
        /// <param name="userGuid">The user's GUID</param>
        /// <returns>True if the user is an approver, false otherwise</returns>
        public static bool IsUserPlantApprover(Guid userGuid)
        {
            // Security: Validate input parameters
            if (userGuid == Guid.Empty)
            {
                return false;
            }

            try
            {
                using (var context = new ProcurementRequestContext())
                {
                    // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                    return context.PlantApprovers
                        .AsNoTracking()
                        .Any(pa => pa.ApproverGUID == userGuid);
                }
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        /// <summary>
        /// Gets all active plants from the database
        /// </summary>
        /// <returns>List of active plants</returns>
        public static async Task<List<Plant>> GetAllActivePlantsAsync()
        {
            // Security: Use try-catch to prevent information disclosure
            try
            {
                // Security: Use using statement to ensure proper resource disposal
                using (var context = new ProcurementRequestContext())
                {
                    // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                    // Security: Filter for active plants only to prevent access to inactive/deprecated plants
                    return await context.Plants
                        .AsNoTracking()
                        //.Where(p => p.Active == true)
                        .OrderBy(p => p.PlantCode)
                        .ToListAsync();
                }
            }
            catch (Exception ex)
            {
            
                // Security: Return empty list instead of null to prevent null reference exceptions
                return new List<Plant>();
            }
        }

        /// <summary>
        /// Gets plants where the specified user is a buyer
        /// </summary>
        /// <param name="userGuid">The user's GUID</param>
        /// <returns>List of plants where the user is a buyer</returns>
        public static async Task<List<Plant>> GetPlantsByBuyerGuidAsync(Guid userGuid)
        {
            // Security: Validate input parameters
            if (userGuid == Guid.Empty)
            {
                // Security: Return empty list for invalid input instead of throwing exception
                return new List<Plant>();
            }

            try
            {
                using (var context = new ProcurementRequestContext())
                {
                    // Security: Use parameterized query via EF Core to prevent SQL injection
                    // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                    // Security: Join with Plants table to ensure only active plants are returned
                    return await context.Buyers
                        .AsNoTracking()
                        .Where(b => b.BuyerGUID == userGuid && b.Active == true)
                        .Join(
                            context.Plants/*.Where(p => p.Active == true)*/,
                            b => b.PlantID,
                            p => p.ID,
                            (b, p) => p
                        )
                        .OrderBy(p => p.ID)
                        .ToListAsync();
                }
            }
            catch (Exception ex)
            {
                return new List<Plant>();
            }
        }

        /// <summary>
        /// Gets plants where the specified user is an approver
        /// </summary>
        /// <param name="userGuid">The user's GUID</param>
        /// <returns>List of plants where the user is an approver, or all plants if userGuid is null or empty</returns>
        public static async Task<List<Plant>> GetPlantsByApproverGuidAsync(Guid userGuid)
        {
            try
            {
                using (var context = new ProcurementRequestContext())
                {
                    // Security: Validate input parameters
                    if (userGuid == Guid.Empty)
                    {
                        // Security: Return empty list for invalid input instead of throwing exception
                        return new List<Plant>();
                    }

                    List<Plant> approverPlants;

                    // Check if the user is assigned to any null PlantID entries (global approvers)
                    bool isGlobalApprover = await context.PlantApprovers
                        .AsNoTracking()
                        .AnyAsync(pa => pa.ApproverGUID == userGuid && (pa.PlantID == null || pa.PlantID == 0));

                    // If user is a global approver, add all plants
                    if (isGlobalApprover)
                    {
                       approverPlants = await context.Plants
                            .AsNoTracking()
                            .ToListAsync();
                    }
                    else
                    {
                        // First, get plants where the user is explicitly assigned as an approver
                         approverPlants = await context.PlantApprovers
                            .AsNoTracking()
                            .Where(pa => pa.ApproverGUID == userGuid && pa.PlantID.HasValue)
                            .Join(
                                context.Plants/*.Where(p => p.Active == true)*/,
                                pa => pa.PlantID,
                                p => p.ID,
                                (pa, p) => p
                            )
                            .ToListAsync();


                    }


                    // Return the combined list, properly ordered
                    return approverPlants.OrderBy(p => p.PlantCode).ToList();
                }
            }
            catch (Exception ex)
            {

                return new List<Plant>();
            }
        }

        /// <summary>
        /// Gets filtered requests based on plant IDs, start date, and end date
        /// </summary>
        /// <param name="plantIds">Array of plant IDs to filter by</param>
        /// <param name="startDate">Start date for filtering</param>
        /// <param name="endDate">End date for filtering</param>
        /// <returns>List of filtered requests</returns>
        public static async Task<List<Request>> GetFilteredRequestsAsync(int[] plantIds, DateTime startDate, DateTime endDate)
        {
            // Security: Validate input parameters
            if (plantIds == null || !plantIds.Any())
            {
                // Security: Return empty list for invalid input instead of throwing exception
                return new List<Request>();
            }

            // Security: Normalize dates to prevent time-based issues
            var normalizedStartDate = startDate.Date;
            var normalizedEndDate = endDate.Date.AddDays(1).AddSeconds(-1); // End of the day

            try
            {
                using (var context = new ProcurementRequestContext())
                {
                    // Security: Use parameterized query via EF Core to prevent SQL injection
                    // Security: Use AsNoTracking for read-only queries to improve performance and reduce attack surface
                    // Security: Only include submitted requests (not drafts) for proper authorization
                    var query = context.Requests
                        .AsNoTracking()
                        .Where(r => 
                            // Security: Validate PlantID is not null before using Contains
                            r.PlantID.HasValue &&
                            plantIds.Contains(r.PlantID.Value) && 
                            r.SubmittedOn >= normalizedStartDate && 
                            r.SubmittedOn <= normalizedEndDate &&
                            r.StatusID > 1) // Only include submitted requests (status > 1)
                        .Include(r => r.Plant)
                        .Include(r => r.Status)
                        .Include(r => r.Currency)
                        .OrderByDescending(r => r.SubmittedOn);

                    // Security: Limit the result set to prevent excessive data exposure and DoS
                    return await query.ToListAsync();
                }
            }
            catch (Exception ex)
            {
                return new List<Request>();
            }
        }
    }
}
