using Microsoft.EntityFrameworkCore;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Infrastructure.Data
{
    public static class DbInitializer
    {
        private const string AdminEmail = "leilacabeleleila@gmail.com";
        private const string AdminPasswordHash = "AQAAAAEAAYagAAAAEA1QjwbmpaseWMlMnVe5IEQDL5/rqzXUzf1jQQPR90pP51uJGLLFlB8lH/H42s5k3w==";

        public static async Task InitializeAsync(Context context, CancellationToken cancellationToken = default)
        {
            var hasChanges = false;

            var adminExists = await context.Users.AnyAsync(
                user => user.Email == AdminEmail || user.Role == Role.Admin,
                cancellationToken);

            if (!adminExists)
            {
                context.Users.Add(new User
                {
                    Id = Guid.NewGuid(),
                    Name = "Leila",
                    Email = AdminEmail,
                    Phone = "14123456789",
                    HashedPassword = AdminPasswordHash,
                    CreatedAt = DateTime.UtcNow,
                    Role = Role.Admin
                });

                hasChanges = true;
            }

            if (!await context.Treatments.AnyAsync(cancellationToken))
            {
                context.Treatments.AddRange(
                    new Treatment
                    {
                        BeautyTreatment = "Corte",
                        Description = "Corte e finalização dos cabelos.",
                        Price = 80m,
                        Duration = 60,
                        IsActive = true
                    },
                    new Treatment
                    {
                        BeautyTreatment = "Escova",
                        Description = "Escova e modelagem dos cabelos.",
                        Price = 60m,
                        Duration = 45,
                        IsActive = true
                    },
                    new Treatment
                    {
                        BeautyTreatment = "Coloração",
                        Description = "Coloração completa dos cabelos.",
                        Price = 250m,
                        Duration = 150,
                        IsActive = true
                    },
                    new Treatment
                    {
                        BeautyTreatment = "Manicure",
                        Description = "Cuidado e esmaltação das unhas das mãos.",
                        Price = 40m,
                        Duration = 45,
                        IsActive = true
                    },
                    new Treatment
                    {
                        BeautyTreatment = "Pedicure",
                        Description = "Cuidado e esmaltação das unhas dos pés.",
                        Price = 45m,
                        Duration = 50,
                        IsActive = true
                    },
                    new Treatment
                    {
                        BeautyTreatment = "Hidratação",
                        Description = "Tratamento hidratante para os cabelos.",
                        Price = 120m,
                        Duration = 60,
                        IsActive = true
                    },
                    new Treatment
                    {
                        BeautyTreatment = "Design de Sobrancelhas",
                        Description = "Design e modelagem das sobrancelhas.",
                        Price = 50m,
                        Duration = 30,
                        IsActive = true
                    });

                hasChanges = true;
            }

            if (!await context.BusinessHours.AnyAsync(cancellationToken))
            {
                var defaultSlots = new List<BusinessHour>();

                foreach (var day in new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
                {
                    defaultSlots.Add(new BusinessHour
                    {
                        Id = Guid.NewGuid(),
                        DayOfWeek = day,
                        StartTime = new TimeOnly(8, 0),
                        EndTime = new TimeOnly(12, 0)
                    });
                    defaultSlots.Add(new BusinessHour
                    {
                        Id = Guid.NewGuid(),
                        DayOfWeek = day,
                        StartTime = new TimeOnly(13, 30),
                        EndTime = new TimeOnly(19, 0)
                    });
                }

                defaultSlots.Add(new BusinessHour
                {
                    Id = Guid.NewGuid(),
                    DayOfWeek = DayOfWeek.Saturday,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(12, 0)
                });
                defaultSlots.Add(new BusinessHour
                {
                    Id = Guid.NewGuid(),
                    DayOfWeek = DayOfWeek.Saturday,
                    StartTime = new TimeOnly(13, 0),
                    EndTime = new TimeOnly(17, 0)
                });

                context.BusinessHours.AddRange(defaultSlots);
                hasChanges = true;
            }

            if (hasChanges)
            {
                await context.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
