using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProcurementRequest.Common
{
    public class RequestNotFoundException : Exception
    {
        public RequestNotFoundException(string message) : base(message) { }
    }
}
