using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ApiDemo.Models
{
    public class Enrolment
    {
        public int EnrolmentId { get; set; }
        public DateTime Date { get; set; }

        // Relaciones
        public int StudentId { get; set; }
        public Student Student { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; }

        public int active { get; set; } // 0 = activo, 1 = inactivo
    }

    public static class EnrolmentEndpoints
    {
        public static void MapEnrolmentEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/Enrolment").WithTags(nameof(Enrolment));

            // 🔹 GET: listar solo inscripciones activas
            group.MapGet("/", async (SchoolContext db) =>
            {
                return await db.Enrolments
                    .Include(e => e.Student)
                    .Include(e => e.Course)
                    .Where(e => e.active == 0)
                    .ToListAsync();
            })
            .WithName("GetAllEnrolments")
            .WithOpenApi();

            // 🔹 GET: obtener por ID (solo si está activo)
            group.MapGet("/{id}", async Task<Results<Ok<Enrolment>, NotFound>> (int id, SchoolContext db) =>
            {
                var enrolment = await db.Enrolments
                    .AsNoTracking()
                    .Include(e => e.Student)
                    .Include(e => e.Course)
                    .FirstOrDefaultAsync(e => e.EnrolmentId == id && e.active == 0);

                return enrolment is not null
                    ? TypedResults.Ok(enrolment)
                    : TypedResults.NotFound();
            })
            .WithName("GetEnrolmentById")
            .WithOpenApi();

            // 🔹 PUT: actualizar (solo si está activa)
            group.MapPut("/{id}", async Task<Results<Ok, NotFound>> (int id, Enrolment enrolment, SchoolContext db) =>
            {
                var affected = await db.Enrolments
                    .Where(e => e.EnrolmentId == id && e.active == 0)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(e => e.Date, enrolment.Date)
                        .SetProperty(e => e.StudentId, enrolment.StudentId)
                        .SetProperty(e => e.CourseId, enrolment.CourseId)
                    );

                return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
            })
            .WithName("UpdateEnrolment")
            .WithOpenApi();

            // 🔹 POST: crear inscripción (activa por defecto)
            group.MapPost("/", async (Enrolment enrolment, SchoolContext db) =>
            {
                enrolment.active = 0; // activo por defecto
                db.Enrolments.Add(enrolment);
                await db.SaveChangesAsync();
                return TypedResults.Created($"/api/Enrolment/{enrolment.EnrolmentId}", enrolment);
            })
            .WithName("CreateEnrolment")
            .WithOpenApi();

            // 🔹 DELETE lógico: marcar como inactiva
            group.MapPost("/delete/{id}", async Task<Results<Ok, NotFound>> (int id, SchoolContext db) =>
            {
                var affected = await db.Enrolments
                    .Where(e => e.EnrolmentId == id && e.active == 0)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(e => e.active, 1)
                    );

                return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
            })
            .WithName("DeleteEnrolment")
            .WithOpenApi();
        }
    }
}
