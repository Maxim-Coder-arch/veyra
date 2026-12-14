namespace Backend.Models;
public class UserStatus
{
    public static UserStatus Active { get;  set; }
    public static UserStatus Banned { get; set; }
    public static UserStatus Deleted { get; set; }
}
