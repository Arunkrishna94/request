using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProcurementRequest.Common
{
    [Serializable]
    public class TemplatedMailInfo
    {
        private string _filePath;

        private List<TemplatePlaceHolder> _placeHolderValues;

        public string FilePath
        {
            get { return _filePath; }
            set { _filePath = value; }
        }


        public List<TemplatePlaceHolder> PlaceHolderValues
        {
            get { return _placeHolderValues; }
            set { _placeHolderValues = value; }
        }
    }
}
