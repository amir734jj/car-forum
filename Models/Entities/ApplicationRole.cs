using Microsoft.AspNetCore.Identity;
using Models.Interfaces;

namespace Models.Entities;

public sealed class ApplicationRole : IdentityRole<Guid>, IEntity;
