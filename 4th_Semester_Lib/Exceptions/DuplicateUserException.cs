using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _4th_Semester_Lib.Exceptions
{
    /// <summary>
    /// Thrown by the repository when the UNIQUE constraints on Username or Email
    /// are violated. Caught by UserService, which returns a generic message so
    /// registration does not reveal which usernames/emails already exist.
    /// </summary>
    public class DuplicateUserException : Exception
    {
        public DuplicateUserException()
            : base("A user with this username or email already exists.")
        {
        }
    }

}
