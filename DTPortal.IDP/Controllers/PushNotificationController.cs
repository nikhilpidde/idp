using DTPortal.Core.Domain.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http.Json;
using Newtonsoft.Json;
using DTPortal.Core.Domain.Services.Communication;
using DTPortal.Core.Utilities;
using DTPortal.Core.DTOs;
using DTPortal.IDP.DTOs;

namespace DTPortal.IDP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PushNotificationController : Controller
    {
        private readonly ILogger<PushNotificationController> _logger;
        private readonly IPushNotificationService _pushNotificationService;

        public PushNotificationController(ILogger<PushNotificationController> logger,
                        IPushNotificationService pushNotificationService)
        {
            _logger = logger;
            _pushNotificationService = pushNotificationService;
        }

        [Route("Send")]
        [HttpPost]
        public async Task<IActionResult> SendPushNotification(
            PushNotificationDTO request)
        {
            var result = await _pushNotificationService.SendNotification(request);
            if (!result.Success)
            {
                // Failure
                var response = new ResponseDTO
                {
                    Success = result.Success,
                    Message = result.Message
                };
                return Ok(response);
            }
            else
            {
                // Success
                var response = new ResponseDTO
                {
                    Success = result.Success,
                    Message = result.Message,
                    Result = result.Result

                };
                return Ok(response);
            }
        }


        [Route("SendDelegation")]
        [HttpPost]
        public async Task<IActionResult> SendPushNotificationRequest(
           DelegationPushNotificationDTO request)
        {
            var result = await _pushNotificationService.SendNotificationDelegationRequest(request);
            if (!result.Success)
            {
                // Failure
                var response = new ResponseDTO
                {
                    Success = result.Success,
                    Message = result.Message
                };
                return Ok(response);
            }
            else
            {
                // Success
                var response = new ResponseDTO
                {
                    Success = result.Success,
                    Message = result.Message,
                    Result = result.Result

                };
                return Ok(response);
            }
        }
    }
}
