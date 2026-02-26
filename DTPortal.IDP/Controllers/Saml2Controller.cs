using DTPortal.Core.Domain.Models;
using DTPortal.Core.Domain.Services;
using DTPortal.Core.Domain.Services.Communication;
using DTPortal.Core.Utilities;
using DTPortal.IDP.Attribute;
using DTPortal.IDP.ViewModel.Saml2;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;

namespace DTPortal.IDP.Controllers
{
    [ServiceFilter(typeof(CustomAuthorizationAttribute))]
    public class Saml2Controller : Controller
    {
        private DTPortal.Core.Domain.Services.IAuthenticationService _authenticationService;
        private readonly IConfigurationService _configurationService;
        private readonly IUserManagementService _userManagementService;
        private readonly IUserConsentService _userConsentService;
        private readonly ILogger<Saml2Controller> _logger;
        private readonly IGlobalConfiguration _globalConfiguration;
        private readonly WebConstants WEBConstants;
        private readonly IHttpClientFactory _httpClientFactory;

        public IConfiguration Configuration { get; }


        public Saml2Controller(ILogger<Saml2Controller> logger,
            IUserConsentService userConsentService,
            IConfigurationService configurationService,
            IConfiguration configuration,
            IGlobalConfiguration globalConfiguration,
            DTPortal.Core.Domain.Services.IAuthenticationService authenticationService,
            IUserManagementService userManagementService,
            IHttpClientFactory httpClientFactory)
        {
            _authenticationService = authenticationService;
            _configurationService = configurationService;
            _userManagementService = userManagementService;
            _userConsentService = userConsentService;
            Configuration = configuration;
            _logger = logger;
            _globalConfiguration = globalConfiguration;
            _httpClientFactory = httpClientFactory;

            var errorConfiguration = _globalConfiguration.
              GetErrorConfiguration();
            if (null == errorConfiguration)
            {
                _logger.LogError("Get Error Configuration failed");
                throw new NullReferenceException();
            }

            WEBConstants = errorConfiguration.WebConstants;
            if (null == WEBConstants)
            {
                _logger.LogError("Get Error Configuration failed");
                throw new NullReferenceException();
            }

        }


        public async Task<string> GetUserInfo()
        {
            try
            {
                _logger.LogDebug("--> GetUserInfo");
                dynamic Result = new JObject();
                var userName = HttpContext.User.Claims.
                    FirstOrDefault(c => c.Type == ClaimTypes.Name).Value;

                var response = await _userManagementService.GetUserAsyncByName(userName);
                if (response == null)
                {
                    Result.Success = false;
                    Result.UserDetails = null;
                    Result.Message = WEBConstants.GetUserFailed;
                    _logger.LogDebug("<-- GetUserInfo");
                    return Result.ToString();
                }

                Result.Success = true;
                Result.UserDetails = JsonConvert.SerializeObject(response);
                _logger.LogDebug("<-- GetUserInfo");
                return Result.ToString();
            }
            catch (Exception e)
            {
                _logger.LogError(" GetUserInfo : {0}", e.Message);

                dynamic Result = new JObject();
                Result.Success = false;
                Result.UserDetails = null;
                Result.Message = e.Message;
                _logger.LogDebug("<-- GetUserInfo");
                return Result.ToString();
            }
        }
        public async Task<Response> Get(string url)
        {
            try
            {
                _logger.LogDebug("--> Get Call saml restApi");
                //var client = new HttpClient();
                HttpClient client = _httpClientFactory.CreateClient();
                client.BaseAddress = new Uri(url);
                var d = url.Length;
                var response = await client.GetAsync(url);
                if (response == null)
                {
                    Response error = new Response();
                    error.Success = false;
                    error.Result = "500";
                    error.Message = WEBConstants.InternalError.En;
                    _logger.LogDebug("<-- Get Call saml restApi");
                    return error;
                }
                if (!response.IsSuccessStatusCode)
                {
                    Response error = new Response();
                    error.Success = false;
                    error.Result = response.StatusCode.ToString();
                    error.Message = response.ReasonPhrase;
                    _logger.LogDebug("<-- Get Call saml restApi");
                    return error;
                }
                else
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    _logger.LogDebug("<-- Get Call saml restApi");
                    return JsonConvert.DeserializeObject<Response>(responseString);
                }
            }
            catch (Exception e)
            {
                Response error = new Response();
                error.Success = false;
                error.Result = null;
                error.Message = e.Message;
                _logger.LogError("Get Call saml restApi : {0}", e.Message);
                return error;
            }
        }

        public async Task<Response> Post(string url, Dictionary<string, string> data)
        {
            try
            {
                _logger.LogDebug("--> Post Call saml restApi");
                var content = new FormUrlEncodedContent(data);
                //var client = new HttpClient();
                HttpClient client = _httpClientFactory.CreateClient();
                client.BaseAddress = new Uri(url);

                var response = await client.PostAsync(url, content);
                if (response == null)
                {
                    Response error = new Response();
                    error.Success = false;
                    error.Result = "500";
                    error.Message = WEBConstants.InternalError.En;
                    _logger.LogDebug("<-- Post Call saml restApi");
                    return error;
                }
                if (!response.IsSuccessStatusCode)
                {
                    Response error = new Response();
                    error.Success = false;
                    error.Result = response.StatusCode.ToString();
                    error.Message = response.ReasonPhrase;
                    _logger.LogDebug("<-- Post Call saml restApi");
                    return error;
                }
                else
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    _logger.LogDebug("<-- Post Call saml restApi");
                    return JsonConvert.DeserializeObject<Response>(responseString);
                }
            }
            catch (Exception e)
            {
                Response error = new Response();
                error.Success = false;
                error.Result = null;
                error.Message = e.Message;
                _logger.LogError("Post Call saml restApi : {0}", e.Message);
                return error;
            }
        }

        [HttpGet]
        public async Task<IActionResult> metadata(string id)
        {

            try
            {
                _logger.LogDebug(" -- > metadata");

                string Url = Configuration.GetValue<string>("Saml2RestUrl") +
                    "/SingleSignOnService/" + id;
                var uriBuilder = new UriBuilder(Url);
                var query = HttpUtility.ParseQueryString(Request.QueryString.Value);
                uriBuilder.Query = query.ToString();
                Url = uriBuilder.ToString();

                var response = await Get(Url);
                if (response.Success)
                {
                    _logger.LogDebug(" <-- metadata");
                    return Ok(response);
                }
                else
                {
                    _logger.LogDebug(" <-- metadata");
                    ViewBag.error = "Internal_Error";
                    ViewBag.error_description = "Internal Server Error ";
                    return View("Error");
                }
            }
            catch (Exception e)
            {
                _logger.LogError(" metadata : {0}", e.Message);
                ViewBag.error = "Internal_Error";
                ViewBag.error_description = "Internal Server Error ";
                return View("Error");
            }
        }

        [HttpGet]
        public async Task<IActionResult> SingleSignOnService(string id,
            Saml2RequestQueryParam model)
        {
            try
            {
                _logger.LogDebug(" --> SingleSignOnService get");

                var GlobalSession = HttpContext.User.Claims.
                    FirstOrDefault(c => c.Type == "Session").Value;
                if (string.IsNullOrEmpty(GlobalSession))
                {
                    _logger.LogError(" SingleSignOnService : Global session not found ");
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = WEBConstants.SomethingWrong;
                    return View("Error");
                }

                JObject Config = JObject.Parse(await GetUserInfo());
                if (!Config["Success"].Value<bool>())
                {
                    _logger.LogError(" SingleSignOnService get : {0}",
                        Config["Message"].Value<string>());
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = WEBConstants.GetUserFailed;
                    return View("Error");
                }

                string Url = Configuration.GetValue<string>("Saml2RestUrl") +
                    "/SingleSignOnService/" + id;
                var uriBuilder = new UriBuilder(Url);
                var query = HttpUtility.ParseQueryString(Request.QueryString.Value);
                query["UserObj"] = Config["UserDetails"].ToString().Replace("\r\n", "");
                uriBuilder.Query = query.ToString();
                Url = uriBuilder.ToString();

                var response = await Get(Url);
                if (response == null)
                {
                    _logger.LogError("SingleSignOnService get: Response value " +
                        "getting null ");
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = WEBConstants.SomethingWrong;
                    return View("Error");
                }
                if (response.Success)
                {
                    IList<string> scopes = new List<string>() { "urn:idp:digitalid:profile",
                        "urn:idp:digitalid:signin" };
                    var result = await _userConsentService.CheckUserConsent(id,
                        GlobalSession, scopes);
                    if (result == null)
                    {
                        _logger.LogError("SingleSignOnService get: Response value" +
                            " getting null in CheckUserConsent ");
                        ViewBag.error = WEBConstants.InternalError;
                        ViewBag.error_description = WEBConstants.SomethingWrong;
                        return View("Error");
                    }
                    if (result.Success)
                    {
                        _logger.LogDebug("<--- SingleSignOnService get");
                        return View("Action", JsonConvert
                            .DeserializeObject<Saml2Response>(response.Result));

                    }
                    else
                    {
                        if (response.Message.StartsWith("User denied consent") ||
                         response.Message.StartsWith("Subscriber denied consent"))
                        {
                            _logger.LogDebug("<--- SingleSignOnService get");
                            ViewBag.error = "Access_Denied";
                            ViewBag.error_description = WEBConstants.DeniedConsent;
                            return View("Error");
                        }
                        else if (response.Message == "Client is not Active")
                        {
                            _logger.LogDebug("<--- SingleSignOnService get");
                            ViewBag.error = "Access_Denied";
                            ViewBag.error_description = WEBConstants.ClientNotActive;
                            return View("Error");

                        }
                        else if (response.Message.StartsWith("User Consent Required for") ||
                         response.Message.StartsWith("Subscriber Consent Required for"))
                        {
                            var UserName = HttpContext.User.Claims.
                                FirstOrDefault(c => c.Type == ClaimTypes.Name).Value;



                            var IDPconfigInDB = await _configurationService
                                .GetConfigurationAsync<idp_configuration>("IDP_Configuration");
                            if (IDPconfigInDB == null)
                            {
                                _logger.LogError("GetCode:fail to get idp_configuration");
                                ViewBag.error = WEBConstants.InternalError;
                                ViewBag.error_description = WEBConstants.SomethingWrong;
                                return View("Error");
                            }

                            dynamic common = IDPconfigInDB.common;
                            var consent = common["consent"].ToString();

                            JArray jsonObject = JsonConvert.DeserializeObject<JArray>(consent);
                            List<string> scopeListForConsent = result.Result.Scopes.ToList<string>();
                            var scopeList = new List<ScopeDetails>() { };

                            foreach (var key in scopeListForConsent)
                            {
                                foreach (JObject obj in jsonObject.Children<JObject>())
                                {
                                    if (obj.ContainsKey(key))
                                    {
                                        var description = obj.GetValue(key).ToString();
                                        scopeList.Add(new ScopeDetails
                                        {
                                            name = key,
                                            description = description
                                        });
                                    }
                                };
                            };

                            var consentModel = new ConsentViewModel
                            {
                                client_ID = id,
                                username = UserName,
                                SAMLResponse = response.Result,
                                Application_Name = result.Result.ApplicationName,
                                suid = result.Result.Suid,
                                scopes = scopeListForConsent,
                                scopesList = scopeList
                            };
                            _logger.LogDebug("<--- SingleSignOnService get");
                            return View("ConsentPage", consentModel);

                        }
                        else
                        {
                            ViewBag.error = WEBConstants.InternalError;
                            ViewBag.error_description = response.Message;
                            return View("Error");
                        }
                    }

                }
                else
                {

                    if (string.IsNullOrEmpty(response.Message))
                    {
                        _logger.LogError(" SingleSignOnService get : Internal Server Error");
                        ViewBag.error = WEBConstants.InternalError;
                        ViewBag.error_description = WEBConstants.SomethingWrong;
                        return View("Error");
                    }
                    else
                    {
                        _logger.LogError(" SingleSignOnService get : {0}", response.Message);
                        ViewBag.error = "Invalid Request";
                        ViewBag.error_description = response.Message;
                        return View("Error");
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogError(" SingleSignOnService get : {0}", e.Message);
                ViewBag.error = WEBConstants.InternalError;
                ViewBag.error_description = WEBConstants.SomethingWrong;
                return View("Error");
            }
        }

        [HttpPost]
        public async Task<IActionResult> SingleSignOnService(string id,
            Saml2RequestBodyParam model)
        {

            try
            {
                _logger.LogDebug("---> SingleSignOnService post");
                var GlobalSession = HttpContext.User.Claims.
                    FirstOrDefault(c => c.Type == "Session").Value;
                if (string.IsNullOrEmpty(GlobalSession))
                {
                    _logger.LogError(" SingleSignOnService post : Global session not found");
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = WEBConstants.SomethingWrong;
                    return View("Error");
                }

                JObject Config = JObject.Parse(await GetUserInfo());
                if (!Config["Success"].Value<bool>())
                {
                    _logger.LogError(" SingleSignOnService post : {0}",
                        Config["Message"].Value<string>());
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = WEBConstants.GetUserFailed;
                    return View("Error");
                }

                Dictionary<string, string> Data = new Dictionary<string, string>();
                Data.Add("SAMLRequest", model.SAMLRequest);
                Data.Add("UserObj", Config["UserDetails"].ToString().Replace("\r\n", ""));

                var Url = Configuration.GetValue<string>("Saml2RestUrl") +
                    "/SingleSignOnService/" + id;

                var response = await Post(Url, Data);
                if (response == null)
                {
                    _logger.LogError("SingleSignOnService post: Response value getting null");
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = WEBConstants.SomethingWrong;
                    return View("Error");
                }
                if (response.Success)
                {
                    IList<string> scopes = new List<string>() { "urn:idp:digitalid:profile",
                        "urn:idp:digitalid:signin" };
                    var result = await _userConsentService.CheckUserConsent(id,
                        GlobalSession, scopes);
                    if (result == null)
                    {
                        _logger.LogError("SingleSignOnService post: Response value " +
                            "getting null in CheckUserConsent ");
                        ViewBag.error = WEBConstants.InternalError;
                        ViewBag.error_description = WEBConstants.SomethingWrong;
                        return View("Error");
                    }
                    if (result.Success)
                    {
                        _logger.LogDebug("<--- SingleSignOnService post");
                        return View("Action", JsonConvert
                            .DeserializeObject<Saml2Response>(response.Result));

                    }
                    else
                    {
                        if (response.Message.StartsWith("User denied consent") ||
                         response.Message.StartsWith("Subscriber denied consent"))
                        {
                            _logger.LogDebug("<--- SingleSignOnService post");
                            ViewBag.error = "Access_Denied";
                            ViewBag.error_description = WEBConstants.DeniedConsent;
                            return View("Error");
                        }
                        else if (response.Message == "Client is not Active")
                        {
                            _logger.LogDebug("<--- SingleSignOnService post");
                            ViewBag.error = "Access_Denied";
                            ViewBag.error_description = WEBConstants.ClientNotActive;
                            return View("Error");

                        }
                        else if (response.Message.StartsWith("User Consent Required for") ||
                         response.Message.StartsWith("Subscriber Consent Required for"))
                        {
                            var UserName = HttpContext.User.Claims.
                                FirstOrDefault(c => c.Type == ClaimTypes.Name).Value;

                            var IDPconfigInDB = await _configurationService
                                .GetConfigurationAsync<idp_configuration>("IDP_Configuration");
                            if (IDPconfigInDB == null)
                            {
                                _logger.LogError("GetCode:fail to get idp_configuration");
                                ViewBag.error = WEBConstants.InternalError;
                                ViewBag.error_description = WEBConstants.SomethingWrong;
                                return View("Error");
                            }

                            dynamic common = IDPconfigInDB.common;
                            var consent = common["consent"].ToString();

                            JArray jsonObject = JsonConvert.
                                DeserializeObject<JArray>(consent);
                            List<string> scopeListForConsent = result.Result.
                                Scopes.ToList<string>();
                            var scopeList = new List<ScopeDetails>() { };

                            foreach (var key in scopeListForConsent)
                            {
                                foreach (JObject obj in jsonObject.Children<JObject>())
                                {
                                    if (obj.ContainsKey(key))
                                    {
                                        var description = obj.GetValue(key).ToString();
                                        scopeList.Add(new ScopeDetails
                                        {
                                            name = key,
                                            description = description
                                        });
                                    }
                                };
                            };

                            var consentModel = new ConsentViewModel
                            {
                                client_ID = id,
                                username = UserName,
                                SAMLResponse = response.Result,
                                Application_Name = result.Result.ApplicationName,
                                suid = result.Result.Suid,
                                scopes = scopeListForConsent,
                                scopesList = scopeList
                            };
                            _logger.LogDebug("<--- SingleSignOnService post");
                            return View("ConsentPage", consentModel);

                        }
                        else
                        {
                            ViewBag.error = WEBConstants.InternalError;
                            ViewBag.error_description = response.Message;
                            return View("Error");
                        }

                    }
                }
                else
                {
                    if (string.IsNullOrEmpty(response.Message))
                    {
                        _logger.LogError(" SingleSignOnService post : Internal Server Error");
                        ViewBag.error = WEBConstants.InternalError;
                        ViewBag.error_description = WEBConstants.SomethingWrong;
                        return View("Error");
                    }
                    else
                    {
                        _logger.LogError(" SingleSignOnService post : {0}", response.Message);
                        ViewBag.error = "Invalid Request";
                        ViewBag.error_description = response.Message;
                        return View("Error");
                    }
                }

                //return Ok(response);
            }
            catch (Exception e)
            {
                _logger.LogError(" SingleSignOnService post : {0}", e.Message);
                ViewBag.error = WEBConstants.InternalError;
                ViewBag.error_description = WEBConstants.SomethingWrong;
                return View("Error");
            }
        }

        [HttpGet]
        public async Task<IActionResult> SingleLogoutService(string id, Saml2RequestQueryParam model)
        {

            try
            {
                _logger.LogDebug("---> SingleLogoutService get");
                //if (!User.Identity.IsAuthenticated)
                //{
                //    _logger.LogError(" SingleLogoutService post :" +
                //        " user is not authenticated");
                //    ViewBag.error = "Invalid Request";
                //    ViewBag.error_description = "User has not authenticated Or " +
                //        "session is already logout";
                //    return View("Error");
                //}

                string Url = Configuration.GetValue<string>("Saml2RestUrl") +
                    "/SingleLogoutService/" + id;

                var uriBuilder = new UriBuilder(Url);
                var query = HttpUtility.ParseQueryString(Request.QueryString.Value);
                uriBuilder.Query = query.ToString();
                Url = uriBuilder.ToString();

                var response = await Get(Url);
                if (response.Success)
                {
                    if (HttpContext.User.Claims.Count() != 0)
                    {
                        var GlobalSession = HttpContext.User.Claims
                            .FirstOrDefault(c => c.Type == "Session").Value;
                        if (!string.IsNullOrEmpty(GlobalSession))
                        {
                            var data = new LogoutUserRequest
                            {
                                GlobalSession = GlobalSession
                            };
                            var result = await _authenticationService.LogoutUser(data);

                        }
                    }
                    var login = HttpContext.SignOutAsync(CookieAuthenticationDefaults
                                                     .AuthenticationScheme);
                    _logger.LogDebug("<--- SingleLogoutService get");
                    return View("Action", JsonConvert.
                        DeserializeObject<Saml2Response>(response.Result));
                }
                else
                {
                    if (string.IsNullOrEmpty(response.Message))
                    {
                        _logger.LogError(" SingleLogoutService get : Internal Server Error");
                        ViewBag.error = WEBConstants.InternalError;
                        ViewBag.error_description = WEBConstants.SomethingWrong;
                        return View("Error");
                    }
                    else
                    {
                        _logger.LogError(" SingleLogoutService get : {0}",
                            response.Message);
                        ViewBag.error = "Invalid Request";
                        ViewBag.error_description = response.Message;
                        return View("Error");
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogError(" SingleLogoutService get : {0}", e.Message);
                ViewBag.error = WEBConstants.InternalError;
                ViewBag.error_description = WEBConstants.SomethingWrong;
                return View("Error");
            }
        }

        [HttpPost]
        public async Task<IActionResult> SingleLogoutService(string id,
            Saml2RequestBodyParam model)
        {

            try
            {
                _logger.LogDebug("---> SingleLogoutService post");
                //if (!User.Identity.IsAuthenticated)
                //{
                //    _logger.LogError(" SingleLogoutService post : User has not authenticated" +
                //        " Or session is already logout");
                //    ViewBag.error = "Invalid Request";
                //    ViewBag.error_description = "User has not authenticated Or session is already logout";
                //    return View("Error");
                //}

                Dictionary<string, string> Data = new Dictionary<string, string>();
                Data.Add("SAMLRequest", model.SAMLRequest);

                if (!string.IsNullOrEmpty(model.RelayState))
                    Data.Add("RelayState", model.RelayState);

                var Url = Configuration.GetValue<string>("Saml2RestUrl") +
                    "/SingleLogoutService/" + id;
                var response = await Post(Url, Data);
                if (response.Success)
                {
                    if (HttpContext.User.Claims.Count() != 0)
                    {
                        var GlobalSession = HttpContext.User.Claims
                            .FirstOrDefault(c => c.Type == "Session").Value;
                        if (!string.IsNullOrEmpty(GlobalSession))
                        {
                            var data = new LogoutUserRequest
                            {
                                GlobalSession = GlobalSession
                            };
                            var result = await _authenticationService.LogoutUser(data);

                        }
                    }
                    var login = HttpContext.
                        SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    _logger.LogDebug("<--- SingleLogoutService post");
                    return View("Action", JsonConvert
                        .DeserializeObject<Saml2Response>(response.Result));
                }
                else
                {
                    if (string.IsNullOrEmpty(response.Message))
                    {
                        _logger.LogError(" SingleLogoutService post : Internal Server Error");
                        ViewBag.error = WEBConstants.InternalError;
                        ViewBag.error_description = WEBConstants.SomethingWrong;
                        return View("Error");
                    }
                    else
                    {
                        _logger.LogError(" SingleLogoutService post : {0}",
                            response.Message);
                        ViewBag.error = "Invalid Request";
                        ViewBag.error_description = response.Message;
                        return View("Error");
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogError(" SingleLogoutService post : {0}", e.Message);
                ViewBag.error = WEBConstants.InternalError;
                ViewBag.error_description = WEBConstants.SomethingWrong;
                return View("Error");
            }
        }


        [Route("Allow")]
        [HttpPost]
        public async Task<IActionResult> Allow(ConsentViewModel model)
        {
            try
            {
                _logger.LogDebug("---> Allow");
                JArray array = new JArray();
                foreach (var element in model.scopes)
                {
                    dynamic Arrayobj = new JObject();
                    Arrayobj.scope = element;
                    Arrayobj.permission = true;
                    Arrayobj.created_date = DateTime.Now;
                    array.Add(Arrayobj);
                }

                dynamic obj = new JObject();
                obj.approved_scopes = array;

                var data = new UserConsent
                {
                    ClientId = model.client_ID,
                    Suid = model.suid,
                    Scopes = obj.ToString()
                };

                var response = await _userConsentService.ModifyUserConsent(data);
                if (response.Success)
                {
                    _logger.LogDebug("<--- Allow");
                    return View("Action", JsonConvert
                        .DeserializeObject<Saml2Response>(model.SAMLResponse));
                }
                else
                {
                    _logger.LogError(" Allow : {0}", response.Message);
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = response.Message;
                    return View("Error");
                }


            }
            catch (Exception e)
            {
                _logger.LogError(" Allow : {0}", e.Message);

                ViewBag.error = WEBConstants.InternalError;
                ViewBag.error_description = WEBConstants.SomethingWrong;
                return View("Error");
            }
        }

        [Route("Deny")]
        [HttpPost]
        public async Task<IActionResult> Deny(ConsentViewModel model)
        {
            try
            {
                _logger.LogDebug("---> Deny");
                JArray array = new JArray();
                foreach (var element in model.scopes)
                {
                    dynamic Arrayobj = new JObject();
                    Arrayobj.scope = element;
                    Arrayobj.permission = false;
                    Arrayobj.created_date = DateTime.Now;
                    array.Add(Arrayobj);
                }

                dynamic obj = new JObject();
                obj.approved_scopes = array;

                var data = new UserConsent
                {
                    ClientId = model.client_ID,
                    Suid = model.suid,
                    Scopes = obj.ToString()
                };

                var response = await _userConsentService.ModifyUserConsent(data);
                if (response.Success)
                {
                    ViewBag.error = "Access denied";
                    ViewBag.error_description = WEBConstants.DeniedConsent;
                    return View("Error");
                }
                else
                {
                    ViewBag.error = WEBConstants.InternalError;
                    ViewBag.error_description = WEBConstants.SomethingWrong;
                    return View("Error");
                }


            }
            catch (Exception e)
            {
                _logger.LogError(" Deny : {0}", e.Message);
                ViewBag.error = WEBConstants.InternalError;
                ViewBag.error_description = WEBConstants.SomethingWrong;
                return View("Error");
            }
        }


    }
}
