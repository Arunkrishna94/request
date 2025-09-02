using System;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CommScope.AppHelper;
namespace ProcurementRequest.Common.Business
{
    public static class AttachmentBusiness
    { 
    
        public static List<ItemAttachment> GetitemAttachmentsByItemID(int itemID)
        {
            List<ItemAttachment> attachmentList = new List<ItemAttachment>();
            using (var context = new ProcurementRequestContext())
            {
                attachmentList = context.ItemAttachments.Where(c => c.ItemID == itemID).OrderByDescending(c => c.CreatedOn).ToList();
            }

            return attachmentList;
        }

        public static List<RequestAttachment> GetRequestAttachmentByRequestID(int requestID)
        {
            List<RequestAttachment> attachmentList = new List<RequestAttachment>();
            ProcurementRequestContext proCtx = new ProcurementRequestContext();
            attachmentList = proCtx.RequestAttachments.Where(c => c.RequestID == requestID).OrderByDescending(c=>c.CreatedOn).ToList();
            return attachmentList;
        }

        public static void DeleteItemAttachement(ItemAttachment attachment)
        {
            using (var context = new ProcurementRequestContext())
            {
                context.ItemAttachments.Remove(attachment);

                context.SaveChanges();
            }  
        }

        public static void DeleteRequestAttachement(RequestAttachment attachment)
        {

            ProcurementRequestContext proCtx = new ProcurementRequestContext();

            proCtx.RequestAttachments.Remove(attachment);

            proCtx.SaveChanges();

        }
        public static int AddItemAttachement(ItemAttachment attachment)
        {
            int attachmentID = 0;

            ProcurementRequestContext proCtx = new ProcurementRequestContext();


            proCtx.ItemAttachments.Add(attachment);

            proCtx.SaveChanges();
            attachmentID = attachment.ID;

            return attachmentID;
        }

        public static int AddRequestAttachement(RequestAttachment attachment)
        {
            int attachmentID = 0;

            ProcurementRequestContext proCtx = new ProcurementRequestContext();
            proCtx.RequestAttachments.Add(attachment);
            proCtx.SaveChanges();
            attachmentID = attachment.ID;

            return attachmentID;
        }

    }
}
