using DTPortal.Core.Domain.Models;
using DTPortal.Core.Domain.Services;
using DTPortal.Core.Utilities;
using DTPortal.IDP.ViewModel.Registration;
using Fido2NetLib;
using Fido2NetLib.Development;
using Fido2NetLib.Objects;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PeterO.Cbor;
using System.IO;
using DTPortal.Core.Domain.Services.Communication;
using Microsoft.Extensions.Logging;
using DTPortal.Core.Constants;

namespace DTPortal.IDP.Controllers
{
    public class RegistrationController : Controller
    {
        private readonly IFido2 fido2;
        private readonly IUserManagementService _userService;
        private readonly ILogger<RegistrationController> _logger;
        private readonly IHelper _helper;
        public IConfiguration Configuration { get; }
        public RegistrationController(ILogger<RegistrationController> logger,
             ILogClient logClient, IConfiguration configuration, IHelper helper,
             IFido2 fido2, IUserManagementService userService)
        {
            _userService = userService;
            this.fido2 = fido2;
            Configuration = configuration;
            _logger = logger;
            _helper = helper;
        }


        [HttpGet]
        public async Task<IActionResult> Index(int Request_type,
            string Request_code = null, string Request_for = null)
        {
            try
            {
                _logger.LogDebug("--->Registration Get");
                if (string.IsNullOrEmpty(Request_code))
                {
                    _logger.LogError("Registration Get : missing request_code ");
                    ViewBag.error = "Invalid request";
                    ViewBag.error_description = _helper.GetErrorMsg(ErrorCodes.REG_GET_MISSING_REQ_CODE);
                    return View("Errorp");
                }
                UserResponse Response;

                if (Request_type == 0)
                    Response = await _userService.VerifyToken(Request_code,
                        "https://localhost:44319/",
                        "https://localhost:44319/authorization",
                        false,
                        false,
                        false
                        );
                else
                    Response = await _userService.VerifyDeviceRegistrationToken(Request_code);


                if (Response == null)
                {
                    _logger.LogError("Registration Get: Response value getting null ");
                    ViewBag.error = "Internal_Error";
                    ViewBag.error_description = _helper.GetErrorMsg(ErrorCodes.REG_GET_VERIFYTOKEN_RES_NULL); 
                    return View("Error");
                }
                if (!Response.Success)
                {
                    _logger.LogError("Registration Get {0}:" + Response.Message);
                    ViewBag.error = "Invalid request";
                    return View("Errorp");
                }

                var model = new RegistrationViewModel
                {
                    userDetails = JsonConvert.SerializeObject(Response.Result),
                    suid = Response.Result.Uuid,
                    FullName = Response.Result.FullName,
                    // Origin = Configuration["fido2:origin"]
                };

                //var model = new RegistrationViewModel
                //{
                //    userDetails = "Sachin",
                //    suid = "Sachin",
                //    FullName = "Sachin",
                //    Origin = Configuration["fido2:origin"]
                //};
                HttpContext.Response.Cookies.Append("RegistrationType",Request_type.ToString());

                //HttpContext.Session.SetInt32("RegistrationType", Request_type);
                _logger.LogDebug("<----Registration Get");
                return View(model);
            }
            catch (Exception e)
            {
                _logger.LogError("Registration Get:{0}", e.Message);
                return Json(new AssertionOptions { Status = "error", ErrorMessage = e.Message });
            }
        }

        [HttpPost]
        public ActionResult CredentialOptions([FromBody] RegistrationViewModel model)
        {
            try
            {
                _logger.LogDebug("---> CredentialOptions");
                var user = new Fido2User
                {
                    DisplayName = $"{model.FullName}",
                    Name = model.suid,
                    Id = Encoding.UTF8.GetBytes(model.ToString())
                };

                var userVerification = "preferred";
                var authenticatorSelection = new AuthenticatorSelection
                {
                    RequireResidentKey = false,
                    UserVerification = userVerification.ToEnum<UserVerificationRequirement>()
                };

                var Extention = new AuthenticationExtensionsClientInputs()
                {
                    Extensions = true,
                    UserVerificationIndex = true,
                    Location = true,
                    UserVerificationMethod = true,
                    BiometricAuthenticatorPerformanceBounds = new AuthenticatorBiometricPerfBounds
                    {
                        FAR = float.MaxValue,
                        FRR = float.MaxValue
                    }
                };

                var options = fido2.RequestNewCredential(user, new List<PublicKeyCredentialDescriptor>(),
                    authenticatorSelection, AttestationConveyancePreference.Direct, Extention);

                options.PubKeyCredParams.RemoveAll(x => x.Alg != COSE.Algorithm.ES256);

                options.Timeout = 300000;

                HttpContext.Response.Cookies.Append("fido2.attestationOptions",
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(options.ToJson())));

                //HttpContext.Session.SetString("fido2.attestationOptions", options.ToJson());
                _logger.LogDebug("<--- CredentialOptions");
                return Json(new { option = options.ToJson().ToString() });
            }
            catch (Exception e)
            {
                _logger.LogError("CredentialOptions:{0}", e.Message);
                return Json(new AssertionOptions { Status = "error", ErrorMessage = e.Message });
            }
        }

        private bool IsCredentialUnique(
            IsCredentialIdUniqueToUserParams userParams)
        {
            return true;
        }

        [HttpGet]
        public IActionResult Error(string error = null, string error_description = null)
        {
            ViewBag.error = (string.IsNullOrEmpty(error)) ? "Internal error" : error;
            ViewBag.error_description = (string.IsNullOrEmpty(error_description)) ?
                "Internal server error" : error_description;
            return View("Errorp");
        }

        [HttpGet]
        public IActionResult RegistrationSuccess()
        {
            ViewBag.LoginUrl = Configuration["DTPortalLoginUrl"];
            return View();
        }
    }
}
