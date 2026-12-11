
using Microsoft.AspNetCore.Identity;

var hasher = new PasswordHasher<object>();
var user = new object();

string password = "Ahmed@123";

string passwordHash = hasher.HashPassword(user, password);

Console.WriteLine("Generated ASP.NET Identity Password Hash:");
Console.WriteLine(passwordHash);
