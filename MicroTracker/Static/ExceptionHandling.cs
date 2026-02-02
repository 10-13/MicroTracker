using Android.Security.Keystore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MicroTracker.Static
{
    public class ExceptionHandling
    {
        public static Action<Exception> Handler = (Exception ex) =>
        {

            System.Diagnostics.Debug.WriteLine("Unroll:" + ex.Message);
            while (ex.InnerException != null)
            {
                System.Diagnostics.Debug.WriteLine("\tCaused by:" + ex.InnerException.Message);
                ex = ex.InnerException;
            }
            var tr = new System.Diagnostics.StackTrace(ex);
            System.Diagnostics.Debug.WriteLine("Trace:");
            foreach (var frame in tr.GetFrames())
            {
                System.Diagnostics.Debug.WriteLine("\t" + frame.ToString());
            }
        };

        public static void RunWrapped(Action a)
        {
            try
            {
                a();
            }
            catch (Exception ex)
            {
                Handler(ex);
            }
        }
    }
}
