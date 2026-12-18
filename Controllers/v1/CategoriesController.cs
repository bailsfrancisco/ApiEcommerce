using ApiEcommerce.Constants;
using ApiEcommerce.Models;
using ApiEcommerce.Models.Dtos;
using ApiEcommerce.Repository.Interfaces;
using Asp.Versioning;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace ApiEcommerce.Controllers.v1
{
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")] // http:localhost:puerto/categories/...
    [ApiVersion("1.0")] // Especifica la versión de la API para este controladorControllers/v1/CategoriesController.cs
    // [EnableCors(PolicyNames.AllowSpecificOrigin)] // Habilita CORS para este controlador
    [Authorize(Roles = Roles.Admin)] // Requiere autenticación para acceder a los endpoints de este controlador
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryRepository _categoryRepository;
        private readonly IMapper _mapper;

        public CategoriesController(ICategoryRepository categoryRepository, IMapper mapper)
        {
            _categoryRepository = categoryRepository;
            _mapper = mapper;
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        // [MapToApiVersion("1.0")] // Mapea este endpoint a la versión 1.0 de la API
        // [EnableCors(PolicyNames.AllowSpecificOrigin)] // Habilita CORS para este endpoint específico
        [AllowAnonymous] // Permite el acceso a este endpoint sin autenticación, publico.
        [Obsolete("Este endpoint está obsoleto. Use GetCategoriesOrderByName de la versión 2 en su lugar.")]
        public IActionResult GetCategories()
        {
            var categories = _categoryRepository.GetCategories();
            var categoriesDto = new List<CategoryDto>();
            foreach (var category in categories)
            {
                categoriesDto.Add(_mapper.Map<CategoryDto>(category));
            }
            return Ok(new { categories = categoriesDto });
        }

        [HttpGet("{id:int}", Name = "GetCategory")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [AllowAnonymous] // Permite el acceso a este endpoint sin autenticación, publico.
        // [ResponseCache(Duration = 60)] // Habilita la caché de respuestas para este endpoint específico
        [ResponseCache(CacheProfileName = CacheProfiles.Default10Sec)] // Habilita la caché de respuestas para este endpoint específico con un perfil de caché
        public IActionResult GetCategory(int id)
        {
            try
            {
                Console.WriteLine($"Buscando categoría con id {id} (a las {DateTime.Now:HH:mm:ss})...");
                var category = _categoryRepository.GetCategory(id);
                Console.WriteLine($"Categoría encontrada: {category?.Name ?? "No encontrada"}");

                if (category == null)
                {
                    return NotFound($"No se encontró la categoría con id {id}.");
                }

                var categoryDto = _mapper.Map<CategoryDto>(category);

                return Ok(categoryDto);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message ?? $"Error desconocido");
            }
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult CreateCategory ([FromBody] CreateCategoryDto createCategoryDto)
        {
            if (createCategoryDto == null)
            {
                return BadRequest(ModelState);
            }

            if (_categoryRepository.CategoryExists(createCategoryDto.Name))
            {
                ModelState.AddModelError("CustomError", "La categoría que desea crear ya existe.");
                return BadRequest(ModelState);
            }

            var category = _mapper.Map<Category>(createCategoryDto);
            if (!_categoryRepository.CreateCategory(category))
            {
                ModelState.AddModelError("CustomError", $"Algo salió mal, no se pudo crear la categoría {category.Name}.");
                return StatusCode(500, ModelState);
            }

            return CreatedAtRoute("GetCategory", new { id = category.Id}, category);
        }

        [HttpPatch("{id:int}", Name = "UpdateCategory")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult UpdateCategory (int id, [FromBody] CreateCategoryDto updateCategoryDto)
        {
            if (!_categoryRepository.CategoryExists(id))
            {
                return NotFound($"No se encontró la categoría con id {id}.");
            }

            if (updateCategoryDto == null)
            {
                return BadRequest(ModelState);
            }

            if (_categoryRepository.CategoryExists(updateCategoryDto.Name))
            {
                ModelState.AddModelError("CustomError", "La categoría ya existe.");
                return BadRequest(ModelState);
            }

            var category = _mapper.Map<Category>(updateCategoryDto);
            category.Id = id;
            if (!_categoryRepository.UpdateCategory(category))
            {
                ModelState.AddModelError("CustomError", $"Algo salió mal, no se pudo actualizar la categoría {category.Name}.");
                return StatusCode(500, ModelState);
            }

            return NoContent();
        }

        [HttpDelete("{id:int}", Name = "DeleteCategory")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult DeleteCategory (int id)
        {
            if (!_categoryRepository.CategoryExists(id))
            {
                return NotFound($"No se encontró la categoría con id {id}.");
            }

            var category = _categoryRepository.GetCategory(id);
            if (category == null)
            {
                return NotFound($"No se encontró la categoría con id {id}.");
            }

            if (!_categoryRepository.DeleteCategory(category))
            {
                ModelState.AddModelError("CustomError", $"Algo salió mal, no se pudo eliminar la categoría {category.Name}.");
                return StatusCode(500, ModelState);
            }

            return NoContent();
        }
    }
}
