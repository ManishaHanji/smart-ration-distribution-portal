using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ERationCard_API_EF.DAL
{
    public class UserDAL
    {
        ERationCardDBEntities db = new ERationCardDBEntities();

        // Register User
        
        public string RegisterUser(User user)
        {
            try
            {
                // Trim email to avoid spaces from copy-paste
                string email = user.Email?.Trim();

                // Check if email already exists
                var existingUser = db.Users.FirstOrDefault(u => u.Email == email);
                if (existingUser != null)
                {
                    return "Email already exists";
                }

                var newUser = new User
                {
                    FullName = user.FullName,
                    Email = email,
                    PasswordHash = user.PasswordHash,
                    MobileNumber = user.MobileNumber,
                    Address = user.Address,
                    Role = user.Role
                };

                db.Users.Add(newUser);
                db.SaveChanges();

                return "Registration Successful";
            }
            catch (Exception ex)
            {
                // Log ex.InnerException for debugging
                return "Registration failed: " + ex.Message;
            }
        }


        // Login User
        public User LoginUser(User model)
        {
            // Fetch the entity directly from EF
            var user = db.Users
                .FirstOrDefault(u => u.Email == model.Email
                                  && u.PasswordHash == model.PasswordHash);

            // If no match found, return null
            if (user == null)
                return null;

            // Return the entity directly
            return new User
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role
            };
        }

    }
}