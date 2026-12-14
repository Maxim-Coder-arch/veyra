using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChannelController : ControllerBase
    {
        [HttpGet]
        public List<Channel> GetAll()
        {
            return ChannelData.GetMockChannels();
        }
    }
}
