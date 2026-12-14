using Backend.MockData;
using Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VideoController: ControllerBase
    {
        [HttpGet]
        public List<Video> GetAll()
        {
            return VideoData.GetMockVideos();
          
 
        }
    }
       
    }
