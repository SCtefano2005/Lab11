using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ApiDemo.Models
{
    public class Course
    {
        public int CourseId { get; set; }
        public string Course_name { get; set; }
        public string Course_description { get; set; }
        public int active { get; set; } // 0 = activo, 1 = inactivo
    }

    public static class CourseEndpoints
    {
        public static void MapCourseEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/Course").WithTags(nameof(Course));

            // 🔹 GET: todos los cursos activos
            group.MapGet("/", async (SchoolContext db) =>
            {
                return await db.Courses
                    .Where(c => c.active == 0)
                    .ToListAsync();
            })
            .WithName("GetAllCourses")
            .WithOpenApi();

            // 🔹 GET: curso por ID (solo si está activo)
            group.MapGet("/{id}", async Task<Results<Ok<Course>, NotFound>> (int id, SchoolContext db) =>
            {
                var model = await db.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CourseId == id && c.active == 0);

                return model is not null
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
            })
            .WithName("GetCourseById")
            .WithOpenApi();

            // 🔹 PUT: actualizar curso (solo si está activo)
            group.MapPut("/{id}", async Task<Results<Ok, NotFound>> (int id, Course course, SchoolContext db) =>
            {
                var affected = await db.Courses
                    .Where(c => c.CourseId == id && c.active == 0)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(c => c.Course_name, course.Course_name)
                        .SetProperty(c => c.Course_description, course.Course_description)
                    );

                return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
            })
            .WithName("UpdateCourse")
            .WithOpenApi();

            // 🔹 POST: crear nuevo curso (activo por defecto)
            group.MapPost("/", async (Course course, SchoolContext db) =>
            {
                course.active = 0; // activo por defecto
                db.Courses.Add(course);
                await db.SaveChangesAsync();
                return TypedResults.Created($"/api/Course/{course.CourseId}", course);
            })
            .WithName("CreateCourse")
            .WithOpenApi();

            // 🔹 DELETE lógico: marcar como inactivo
            group.MapPost("/delete/{id}", async Task<Results<Ok, NotFound>> (int id, SchoolContext db) =>
            {
                var affected = await db.Courses
                    .Where(c => c.CourseId == id && c.active == 0)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(c => c.active, 1)
                    );

                return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
            })
            .WithName("DeleteCourse")
            .WithOpenApi();
        }
    }
}
