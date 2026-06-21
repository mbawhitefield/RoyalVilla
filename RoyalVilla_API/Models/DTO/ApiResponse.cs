namespace RoyalVilla_API.Models.DTO
{
    public class ApiResponse<TData>
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public string Messsage { get; set; } = string.Empty;
        public TData? Data { get; set; }
        public object? Errors { get; set; }
        public DateTime TimeStamp { get; set; } = DateTime.UtcNow;

        public static ApiResponse<TData> Create(bool success, int statusCode, string message, TData? data = default, object? errors = null)
        {
            return new ApiResponse<TData>
            {
                Success = success,
                StatusCode = statusCode,
                Messsage = message,
                Data = data,
                Errors = errors
            };
        }

        public static ApiResponse<TData> Ok(TData data, string messsage) => Create(true, 200, messsage, data);

        public static ApiResponse<TData> CreatedAt(TData data, string messsage) => Create(true, 201, messsage, data);

        public static ApiResponse<TData> NoContent(string messsage) => Create(true, 204, messsage = "Operation completed successfully");

        public static ApiResponse<TData> NotFound(string messsage) => Create(false, 404, messsage = "Response not found");
        public static ApiResponse<TData> BadRequest(string messsage, object? errors = null) => Create(false, 400, messsage, errors: errors);
        public static ApiResponse<TData> Conflict(string messsage) => Create(false, 409, messsage);
        public static ApiResponse<TData> Error(int statusCode, string message, object? errors = null) =>
            Create(false, statusCode, message, errors: errors);




    }
}
