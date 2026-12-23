using System;
using System.Linq;
using System.Windows.Forms;

namespace CokacRemoteViewer
{
    static class Program
    {
        /// <summary>Optional argument: the address of the host to open.</summary>
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ViewerForm(args.FirstOrDefault()));
        }
    }
}
