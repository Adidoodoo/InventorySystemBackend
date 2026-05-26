using System.Security.Claims;

namespace InventorySystemBackend.Services
{
    public class ClaimsGetter
    {
        private readonly ClaimsPrincipal user;

        public ClaimsGetter(ClaimsPrincipal user)
        {
            this.user = user;
        }

        public string role =>
            user.FindFirst(ClaimTypes.Role)?.Value
            ?? user.FindFirst("role")?.Value
            ?? user.FindFirst("Role")?.Value
            ?? user.FindFirst("employee_role")?.Value
            ?? "UNAUTHORIZED"; // Safely fail instead of crashing

        public string employeeId =>
            user.FindFirst("employee_id")?.Value
            ?? "0";

        public string employeeDisplayId =>
            user.FindFirst("employee_display_id")?.Value
            ?? "UNKNOWN";

        public string employeeName =>
            user.FindFirst(ClaimTypes.Name)?.Value
            ?? user.FindFirst("name")?.Value
            ?? user.FindFirst("employee_name")?.Value
            ?? "Unknown Employee";

        public string branchId =>
            user.FindFirst("branch_id")?.Value ?? "0";

        public string branchDisplayId
        {
            get
            {
                var currentRole = role.ToUpper();
                if (currentRole == "ADMIN") return "ADMIN";
                if (currentRole == "OWNER") return "OWNER";

                return user.FindFirst("branch_display_id")?.Value ?? "UNKNOWN";
            }
        }
    }
}