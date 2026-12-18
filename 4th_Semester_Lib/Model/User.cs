using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _4th_Semester_Lib.Model
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public int FailedLoginCount { get; set; }
        public DateTime? LockoutEnd { get; set; }          // UTC, null = not locked
        public DateTime PasswordChangedAt { get; set; }    // UTC
        public DateTime CreatedAt { get; set; }            // UTC
        public string Role { get; set; } = Roles.User;

    }


}
