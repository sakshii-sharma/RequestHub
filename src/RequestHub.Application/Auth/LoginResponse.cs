using RequestHub.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Auth
{
    public class LoginResponse
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new List<string>();
        public string AccessToken { get; set; } = string.Empty;
    }
}
