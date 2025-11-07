using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ApiDemo.Models
{
    public class Student
    {
        public int StudentId { get; set; }
        public string StudentName { get; set; }
        public string StudenLastName { get; set; }
        public string StudenDNI { get; set; }
        public int active { get; set; } // 0 = activo, 1 = inactivo
    }

    public static class StudentEndpoints
    {
        public static void MapStudentEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/Student").WithTags(nameof(Student));

            // 🔹 GET: listar solo activos
            group.MapGet("/", async (SchoolContext db) =>
            {
                return await db.Students
                    .Where(s => s.active == 0)
                    .ToListAsync();
            })
            .WithName("GetAllStudents")
            .WithOpenApi();

            // 🔹 GET: obtener por ID (solo si está activo)
            group.MapGet("/{id}", async Task<Results<Ok<Student>, NotFound>> (int id, SchoolContext db) =>
            {
                var student = await db.Students
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.StudentId == id && s.active == 0);

                return student is not null
                    ? TypedResults.Ok(student)
                    : TypedResults.NotFound();
            })
            .WithName("GetStudentById")
            .WithOpenApi();

            // 🔹 PUT: actualizar (solo si está activo)
            group.MapPut("/{id}", async Task<Results<Ok, NotFound>> (int id, Student student, SchoolContext db) =>
            {
                var affected = await db.Students
                    .Where(s => s.StudentId == id && s.active == 0)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(s => s.StudentName, student.StudentName)
                        .SetProperty(s => s.StudenLastName, student.StudenLastName)
                        .SetProperty(s => s.StudenDNI, student.StudenDNI)
                    );

                return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
            })
            .WithName("UpdateStudent")
            .WithOpenApi();

            // 🔹 POST: crear estudiante (activo por defecto)
            group.MapPost("/", async (Student student, SchoolContext db) =>
            {
                student.active = 0; // activo por defecto
                db.Students.Add(student);
                await db.SaveChangesAsync();
                return TypedResults.Created($"/api/Student/{student.StudentId}", student);
            })
            .WithName("CreateStudent")
            .WithOpenApi();

            // 🔹 DELETE lógico: marcar como inactivo
            group.MapPost("/delete/{id}", async Task<Results<Ok, NotFound>> (int id, SchoolContext db) =>
            {
                var affected = await db.Students
                    .Where(s => s.StudentId == id && s.active == 0)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(s => s.active, 1)
                    );

                return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
            })
            .WithName("DeleteStudent")
            .WithOpenApi();
        }
    }
}
