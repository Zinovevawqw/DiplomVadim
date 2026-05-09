using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventRegistration.AppData
{
    public static class CurrentUser
    {
        public static User User { get; set; }

        public static bool IsAuthorized => User != null;

        public static void Logout()
        {
            User = null;
        }
    }
}
