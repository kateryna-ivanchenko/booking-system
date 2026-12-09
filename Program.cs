using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using booking_system.data;
using Microsoft.EntityFrameworkCore;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("Jwt:Key is missing.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var cleanErrors = new Dictionary<string, string[]>();

            foreach (var (key, entry) in context.ModelState)
            {
                if (entry.Errors.Count == 0) continue;

                // Skip the generic "The dto field is required." error if there are specific JSON/field errors
                if (key.Equals("dto", StringComparison.OrdinalIgnoreCase) && context.ModelState.Count > 1)
                    continue;

                var fieldName = string.IsNullOrEmpty(key)
                    ? "requestBody"
                    : key.TrimStart('$', '.');

                cleanErrors[fieldName] = entry.Errors.Select(err =>
                {
                    var raw = err.ErrorMessage;

                    if (raw.Contains("could not be converted", StringComparison.OrdinalIgnoreCase) ||
                        raw.Contains("is not valid", StringComparison.OrdinalIgnoreCase) ||
                        raw.Contains("is invalid", StringComparison.OrdinalIgnoreCase))
                    {
                        return $"Field '{fieldName}' has an empty value or an incompatible data type.";
                    }
                    
                    if (raw.Contains("missing required properties", StringComparison.OrdinalIgnoreCase))
                    {
                        var marker = "including the following:";
                        var idx = raw.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                        if (idx >= 0)
                        {
                            var missingFields = raw[(idx + marker.Length)..].Trim();
                            return $"Missing required field(s): {missingFields}.";
                        }

                        return "One or more required fields are missing.";
                    }

                    if (raw.Contains("JSON", StringComparison.OrdinalIgnoreCase) ||
                        raw.Contains("line", StringComparison.OrdinalIgnoreCase) ||
                        raw.Contains("required properties", StringComparison.OrdinalIgnoreCase))
                    {
                        return raw.Contains("required properties", StringComparison.OrdinalIgnoreCase)
                            ? raw
                            : "Malformed JSON syntax. Check commas, quotes, and brackets.";
                    }

                    return string.IsNullOrWhiteSpace(raw)
                        ? $"Invalid value provided for '{fieldName}'."
                        : raw;
                }).ToArray();
            }

            var firstMessage = cleanErrors.Values
                                   .SelectMany(messages => messages)
                                   .FirstOrDefault(msg => !string.IsNullOrWhiteSpace(msg))
                               ?? "Invalid or empty request body.";

            return new BadRequestObjectResult(firstMessage);
        };
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.AllowTrailingCommas = false;
        options.JsonSerializerOptions.ReadCommentHandling = JsonCommentHandling.Disallow;
    });

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT access token (without typing 'Bearer ' if Swagger prepends it)."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Catch unexpected errors safely without leaking internals
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var statusCode = feature?.Error is JsonException
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status500InternalServerError;

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = statusCode == StatusCodes.Status400BadRequest
                ? "Malformed JSON request"
                : "An unexpected server error occurred",
            Detail = statusCode == StatusCodes.Status400BadRequest
                ? "The request body contains invalid JSON syntax or mismatched data types."
                : "Please try again later or contact support.",
            Instance = context.Request.Path
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();