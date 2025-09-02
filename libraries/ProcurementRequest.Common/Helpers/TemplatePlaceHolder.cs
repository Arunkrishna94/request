using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProcurementRequest.Common
{
    [Serializable]
    public class TemplatePlaceHolder
    {
        public TemplatePlaceHolder()
        {

        }
        public TemplatePlaceHolder(string name, string value)
        {
            _name = name;
            _value = value;
        }

        private string _name;
        private string _value;

        public string Value
        {
            get { return _value; }
            set { _value = value; }
        }

        public string Name
        {
            get { return _name; }
            set { _name = value; }
        }
    }
    
}
