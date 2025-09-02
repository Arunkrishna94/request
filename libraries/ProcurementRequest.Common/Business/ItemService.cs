using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace ProcurementRequest.Common.Business
{
    public static class ItemService
    {


        // Add ItemAccount
        public static async Task<int> AddItemAccountAsync(ItemAccount account)
        {
            using (var context = new ProcurementRequestContext())
            {
                context.ItemAccounts.Add(account);
                await context.SaveChangesAsync();
                return account.ID;
            }
        }

        // Update ItemAccount
        public static async Task<bool> UpdateItemAccountAsync(ItemAccount account)
        {
            using (var context = new ProcurementRequestContext())
            {
                var existingAccount = await context.ItemAccounts.FirstOrDefaultAsync(a => a.ID == account.ID);
                if (existingAccount == null)
                    return false;
                context.Entry(existingAccount).CurrentValues.SetValues(account);
                await context.SaveChangesAsync();
                return true;
            }
        }

        // Delete ItemAccount
        public static async Task<bool> DeleteItemAccountAsync(int accountId)
        {
            using (var context = new ProcurementRequestContext())
            {
                var account = await context.ItemAccounts.FindAsync(accountId);
                if (account == null)
                    return false;
                context.ItemAccounts.Remove(account);
                await context.SaveChangesAsync();
                return true;
            }
        }
        // Get RequestItem by ItemId
        public static async Task<RequestItem> GetRequestItemByIdAsync(int itemId)
        {
            using (var context = new ProcurementRequestContext())
            {
                return await context.RequestItems
                    .Include(i => i.ItemAccounts)
                    .Include(i => i.ItemAttachments)
                    .Include(i=>i.Request)
                    .FirstOrDefaultAsync(i => i.ID == itemId);
            }
        }
        // Soft delete: Set isActive to false by itemId
        public static async Task<bool> SetItemInactiveAsync(int itemId)
        {
            using (var context = new ProcurementRequestContext())
            {
                var item = await context.RequestItems.FirstOrDefaultAsync(i => i.ID == itemId);
                if (item == null)
                    return false;
                item.IsActive = false;
                await context.SaveChangesAsync();
                return true;
            }
        }
 

        //Get Item account assignments by item id
        public static async Task<List<ItemAccount>> GetItemAccountsByItemIdAsync(int itemId)
        {
            using (var context = new ProcurementRequestContext())
            {
                return await context.ItemAccounts.AsNoTracking().Include(a=>a.CostCenter).Include(a=>a.ProfitCenter).Where(a => a.ItemID == itemId).ToListAsync();
            }
        }
        // Update only AccountTypeID and DistributeType by Item ID
        public static async Task<bool> UpdateAssignAndDistributeByID(int itemId, int? accountTypeId, string distributeType)
        {
            using (var context = new ProcurementRequestContext())
            {
                var item = await context.RequestItems.FirstOrDefaultAsync(i => i.ID == itemId);
                if (item == null)
                    return false;
                item.AccountType = accountTypeId;
                item.DistributionType = distributeType;
                await context.SaveChangesAsync();
                return true;
            }
        }
    }
}
