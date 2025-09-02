using CommScope.AppHelper;
using System.Linq;
using System.Net.Mail;

namespace ProcurementRequest.Common
{
    public class MailerUtil
    {
        private string _mailServer;

        public string MailServer
        {
            get { return _mailServer; }
            set { _mailServer = value; }
        }
        private string _from;

        public string From
        {
            get { return _from; }
            set { _from = value; }
        }
        private string[] _to;

        public string[] To
        {
            get { return _to; }
            set { _to = value; }
        }
        private string _subject;

        public string Subject
        {
            get { return _subject; }
            set { _subject = value; }
        }
        private bool _isHTML;

        public bool IsHTML
        {
            get { return _isHTML; }
            set { _isHTML = value; }
        }
        private string _body;

        public string Body
        {
            get { return _body; }
            set { _body = value; }
        }

        private string[] _cc;

        public string[] CC
        {
            get { return _cc; }
            set { _cc = value; }
        } 
    }
}

