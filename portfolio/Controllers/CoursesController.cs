
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Npgsql;
using portfolio.Data;
using portfolio.Models;

namespace portfolio.Controllers
{
    public class CoursesController : Controller
    {
        private readonly CourseRepository _courses;
        private readonly ILogger<CoursesController> _logger;

        public CoursesController(
            CourseRepository courses,
            ILogger<CoursesController> logger)
        {
            _courses = courses;
            _logger = logger;
        }

        // DISPLAY ALL COURSES - PUBLIC
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var courses = await _courses.GetAllAsync();
            return View(courses);
        }

        // SHOW ADD COURSE PAGE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        public IActionResult Create()
        {
            return View();
        }

        // SAVE NEW COURSE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course)
        {
            if (!ModelState.IsValid)
                return View(course);

            try
            {
                await _courses.CreateAsync(course);
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                ModelState.AddModelError(
                    nameof(course.Code),
                    "This course code already exists. Please enter a different code.");

                return View(course);
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The selected related record does not exist.");

                return View(course);
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.CheckViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The course information does not meet the database requirements.");

                return View(course);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating course.");

                ModelState.AddModelError(
                    string.Empty,
                    "Something went wrong while saving the course. Please try again.");

                return View(course);
            }
        }

        // SHOW EDIT COURSE PAGE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        public async Task<IActionResult> Edit(long id)
        {
            var course = await _courses.GetByIdAsync(id);

            if (course == null)
                return NotFound();

            return View(course);
        }

        // SAVE UPDATED COURSE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, Course course)
        {
            if (id != course.CourseId)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(course);

            var existingCourse = await _courses.GetByIdAsync(id);

            if (existingCourse == null)
                return NotFound();

            try
            {
                await _courses.UpdateAsync(course);
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                ModelState.AddModelError(
                    nameof(course.Code),
                    "This course code already exists. Please enter a different code.");

                return View(course);
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The selected related record does not exist.");

                return View(course);
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.CheckViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The course information does not meet the database requirements.");

                return View(course);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating course {CourseId}.", id);

                ModelState.AddModelError(
                    string.Empty,
                    "Something went wrong while updating the course. Please try again.");

                return View(course);
            }
        }

        // DELETE COURSE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            var course = await _courses.GetByIdAsync(id);

            if (course == null)
                return NotFound();

            try
            {
                await _courses.DeleteAsync(id);
                TempData["SuccessMessage"] = "Course deleted successfully.";
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                TempData["ErrorMessage"] =
                    "This course cannot be deleted because it is still being used by projects.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting course {CourseId}.", id);

                TempData["ErrorMessage"] =
                    "Something went wrong while deleting the course. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
