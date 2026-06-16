using ERationCard_API_EF.DAL;
using ERationCard_API_EF.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;

namespace ERationCard_API_EF.Controllers
{
    [RoutePrefix("api/user")]
    public class UserController : ApiController
    {
        UserDAL dal = new UserDAL();

        [HttpPost]
        [Route("register")]
        public IHttpActionResult Register(User user)
        {
            var result = dal.RegisterUser(user);

            if (result == "Registration Successful")
                return Ok(result);

            if (result == "Email already exists")
                return BadRequest(result);

            return InternalServerError(new Exception(result));
        }

        [HttpPost]
        [Route("login")]
        public IHttpActionResult Login(User model)
        {
            var user = dal.LoginUser(model);

            if (user == null)
                return BadRequest("Invalid Email or Password");

            return Ok(user);
        }

        [HttpPost]
        [Route("send-otp")]
        public IHttpActionResult SendOTP(OtpModel model)
        {
            try
            {
                EmailHelper.SendOTPEmail(
                    model.Email,
                    model.Name,
                    model.OTP
                );

                return Ok("OTP Sent Successfully");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}