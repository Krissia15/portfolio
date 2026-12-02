
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Npgsql;
using portfolio.Data;
using portfolio.Models;
using System.Text.RegularExpressions;

namespace portfolio.Controllers
{
    public class ProjectsController : Controller
    {
        private readonly ProjectRepository _projects;
        private readonly ProjectImageRepository _images;
        private readonly CourseRepository _courses;
        private readonly ILogger<ProjectsController> _logger;

        public ProjectsController(
            ProjectRepository projects,
            ProjectImageRepository images,
            CourseRepository courses,
            ILogger<ProjectsController> logger)
        {
            _projects = projects;
            _images = images;
            _courses = courses;
            _logger = logger;
        }

        // VALIDATE EXTERNAL URLS AND LOCAL IMAGE PATHS
        private static bool IsValidImageLocation(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            // Local images inside wwwroot/images
            if (Regex.IsMatch(
                value,
                @"(?i)^/images/[A-Za-z0-9._-]+\.(png|jpe?g|webp|gif)$"))
            {
                return true;
            }

            // External HTTP or HTTPS image URLs
            return Regex.IsMatch(value, @"(?i)^https?://\S+$")
                && Uri.TryCreate(
                    value,
                    UriKind.Absolute,
                    out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp ||
                    uri.Scheme == Uri.UriSchemeHttps);
        }

        // READ: DISPLAY ALL PROJECTS AND IMAGES - PUBLIC
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var projects = await _projects.GetAllAsync();
            var allImages = await _images.GetAllAsync();

            ViewBag.Images = allImages
                .GroupBy(image => image.ProjectId)
                .ToDictionary(
                    group => group.Key,
                    group => group.ToList()
                );

            return View(projects);
        }

        // CREATE PROJECT - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Courses = await _courses.GetAllAsync();
            return View();
        }

        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Project project)
        {
            var imageUrls = (project.ImageUrls ?? "")
                .Split(
                    new[] { '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries
                )
                .Select(url => url.Trim())
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .ToList();

            // Validate video URL
            if (!string.IsNullOrWhiteSpace(project.VideoUrl))
            {
                if (!Uri.TryCreate(
                        project.VideoUrl,
                        UriKind.Absolute,
                        out var videoUri) ||
                    (videoUri.Scheme != Uri.UriSchemeHttp &&
                     videoUri.Scheme != Uri.UriSchemeHttps))
                {
                    ModelState.AddModelError(
                        nameof(project.VideoUrl),
                        "Please enter a valid HTTP or HTTPS video URL."
                    );
                }
            }

            // Validate image URLs and local paths line by line
            for (int i = 0; i < imageUrls.Count; i++)
            {
                if (!IsValidImageLocation(imageUrls[i]))
                {
                    ModelState.AddModelError(
                        nameof(project.ImageUrls),
                        $"Image URL or path on line {i + 1} is invalid."
                    );
                }
            }

            // Check duplicate images
            if (imageUrls.Distinct(
                    StringComparer.OrdinalIgnoreCase).Count()
                != imageUrls.Count)
            {
                ModelState.AddModelError(
                    nameof(project.ImageUrls),
                    "Duplicate image URLs or paths are not allowed."
                );
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Courses = await _courses.GetAllAsync();
                return View(project);
            }

            try
            {
                // Save project and images in one transaction
                await _projects.CreateWithImagesAsync(project, imageUrls);

                TempData["SuccessMessage"] =
                    "Project created successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                ModelState.AddModelError(
                    nameof(project.ImageUrls),
                    "One or more image URLs or paths already exist for this project."
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                ModelState.AddModelError(
                    nameof(project.CourseId),
                    "The selected course does not exist."
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.CheckViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Some project information does not meet the database requirements."
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating project.");

                ModelState.AddModelError(
                    string.Empty,
                    "An unexpected error occurred while creating the project."
                );
            }

            ViewBag.Courses = await _courses.GetAllAsync();
            return View(project);
        }

        // EDIT PROJECT - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        public async Task<IActionResult> Edit(long id)
        {
            var project = await _projects.GetByIdAsync(id);

            if (project == null)
                return NotFound();

            ViewBag.Courses = await _courses.GetAllAsync();

            return View(project);
        }

        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, Project project)
        {
            if (id != project.ProjectId)
                return BadRequest();

            var existingProject = await _projects.GetByIdAsync(id);

            if (existingProject == null)
                return NotFound();

            // Validate video URL
            if (!string.IsNullOrWhiteSpace(project.VideoUrl))
            {
                if (!Uri.TryCreate(
                        project.VideoUrl,
                        UriKind.Absolute,
                        out var videoUri) ||
                    (videoUri.Scheme != Uri.UriSchemeHttp &&
                     videoUri.Scheme != Uri.UriSchemeHttps))
                {
                    ModelState.AddModelError(
                        nameof(project.VideoUrl),
                        "Please enter a valid HTTP or HTTPS video URL."
                    );
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Courses = await _courses.GetAllAsync();
                return View(project);
            }

            try
            {
                await _projects.UpdateAsync(project);

                TempData["SuccessMessage"] =
                    "Project updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                ModelState.AddModelError(
                    nameof(project.CourseId),
                    "The selected course does not exist."
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.CheckViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Some project information does not meet the database requirements."
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating project {ProjectId}.",
                    id
                );

                ModelState.AddModelError(
                    string.Empty,
                    "An unexpected error occurred while updating the project."
                );
            }

            ViewBag.Courses = await _courses.GetAllAsync();
            return View(project);
        }

        // DELETE PROJECT - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            var project = await _projects.GetByIdAsync(id);

            if (project == null)
                return NotFound();

            try
            {
                await _projects.DeleteAsync(id);

                TempData["SuccessMessage"] =
                    "Project deleted successfully.";
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                TempData["ErrorMessage"] =
                    "This project cannot be deleted because it is being used by another record.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting project {ProjectId}.",
                    id
                );

                TempData["ErrorMessage"] =
                    "An unexpected error occurred while deleting the project.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ADD PROJECT IMAGE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        public async Task<IActionResult> AddImage(long id)
        {
            var project = await _projects.GetByIdAsync(id);

            if (project == null)
                return NotFound();

            ViewBag.ProjectTitle = project.Title;

            return View(new ProjectImage
            {
                ProjectId = id
            });
        }

        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddImage(ProjectImage image)
        {
            var project = await _projects.GetByIdAsync(image.ProjectId);

            if (project == null)
                return NotFound();

            if (!ModelState.IsValid ||
                !IsValidImageLocation(image.ImageUrl))
            {
                if (ModelState.IsValid)
                {
                    ModelState.AddModelError(
                        nameof(image.ImageUrl),
                        "Please enter a valid HTTP/HTTPS image URL or a local path inside /images/."
                    );
                }

                ViewBag.ProjectTitle = project.Title;
                return View(image);
            }

            try
            {
                await _images.CreateAsync(image);

                TempData["SuccessMessage"] =
                    "Project image added successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                ModelState.AddModelError(
                    nameof(image.ImageUrl),
                    "This image URL or path has already been added to this project."
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The selected project does not exist."
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.CheckViolation)
            {
                ModelState.AddModelError(
                    nameof(image.ImageUrl),
                    "The image URL or path does not meet the database requirements."
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error adding image to project {ProjectId}.",
                    image.ProjectId
                );

                ModelState.AddModelError(
                    string.Empty,
                    "An unexpected error occurred while adding the image."
                );
            }

            ViewBag.ProjectTitle = project.Title;
            return View(image);
        }

        // EDIT PROJECT IMAGE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        public async Task<IActionResult> EditImage(
            long id,
            string imageUrl)
        {
            var images = await _images.GetAllAsync();

            var image = images.FirstOrDefault(i =>
                i.ProjectId == id && i.ImageUrl == imageUrl);

            if (image == null)
                return NotFound();

            return View(image);
        }

        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditImage(
            long projectId,
            string oldImageUrl,
            string newImageUrl)
        {
            var existingImages = await _images.GetAllAsync();

            var oldImageExists = existingImages.Any(i =>
                i.ProjectId == projectId &&
                i.ImageUrl == oldImageUrl);

            if (!oldImageExists)
                return NotFound();

            if (!IsValidImageLocation(newImageUrl))
            {
                ModelState.AddModelError(
                    "newImageUrl",
                    "Please enter a valid HTTP/HTTPS image URL or a local path inside /images/."
                );

                return View(new ProjectImage
                {
                    ProjectId = projectId,
                    ImageUrl = oldImageUrl
                });
            }

            try
            {
                await _images.UpdateAsync(
                    projectId,
                    oldImageUrl,
                    newImageUrl
                );

                TempData["SuccessMessage"] =
                    "Project image updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                ModelState.AddModelError(
                    "newImageUrl",
                    "This image URL or path already exists for this project."
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The selected project does not exist."
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == PostgresErrorCodes.CheckViolation)
            {
                ModelState.AddModelError(
                    "newImageUrl",
                    "The image URL or path does not meet the database requirements."
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating image for project {ProjectId}.",
                    projectId
                );

                ModelState.AddModelError(
                    string.Empty,
                    "An unexpected error occurred while updating the image."
                );
            }

            return View(new ProjectImage
            {
                ProjectId = projectId,
                ImageUrl = oldImageUrl
            });
        }

        // DELETE PROJECT IMAGE - EDITOR ONLY
        [Authorize(Roles = "Editor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(
            long projectId,
            string imageUrl)
        {
            try
            {
                await _images.DeleteAsync(projectId, imageUrl);

                TempData["SuccessMessage"] =
                    "Project image deleted successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting image from project {ProjectId}.",
                    projectId
                );

                TempData["ErrorMessage"] =
                    "An unexpected error occurred while deleting the image.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
