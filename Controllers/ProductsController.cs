using ApiEcommerce.Constants;
using ApiEcommerce.Models;
using ApiEcommerce.Models.Dtos.ProductDtos;
using ApiEcommerce.Models.Dtos.Responses;
using ApiEcommerce.Repository.Interfaces;
using Asp.Versioning;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiEcommerce.Controllers
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [ApiVersionNeutral] // Indica que este controlador es neutral en cuanto a la versión de la API
    [Authorize(Roles = Roles.Admin)]
    public class ProductsController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;

        public ProductsController(IMapper mapper, IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _mapper = mapper;
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        #region Products in pages
        [AllowAnonymous]
        [HttpGet("Paged", Name = "GetProductsInPages")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult GetProductsInPages([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            if (pageNumber <= 0 || pageSize <= 0)
            {
                return BadRequest("El número de página y el tamaño de página deben ser mayores que cero.");
            }

            var products = _productRepository.GetProductsInPages(pageNumber, pageSize);
            if (products.Count == 0)
            {
                return NotFound($"No se encontraron productos para la página {pageNumber} con tamaño {pageSize}.");
            }

            var totalProducts = _productRepository.GetTotalProducts();

            var paginationResponse = new PaginationResponse<ProductDto>(pageNumber, pageSize, totalProducts)
            {
                Items = _mapper.Map<List<ProductDto>>(products)
            };

            return Ok(paginationResponse);
        }
        #endregion

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [AllowAnonymous]
        public IActionResult GetProducts()
        {
            var products = _productRepository.GetProducts();
            var productsDto = _mapper.Map<List<ProductDto>>(products);
            return Ok(productsDto);
        }

        [HttpGet("{id:int}", Name = "GetProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [AllowAnonymous]
        [ResponseCache(CacheProfileName = CacheProfiles.Default20Sec)] // Habilita la caché de respuestas para este endpoint específico con un perfil de caché
        public IActionResult GetProduct(int id)
        {
            try
            {
                Console.WriteLine($"Buscando producto con id {id} (a las {DateTime.Now:HH:mm:ss})...");
                var product = _productRepository.GetProduct(id);
                Console.WriteLine($"Producto encontrado: {product?.Name ?? "No encontrado"}");

                if (product == null)
                {
                    return NotFound($"No se encontró el producto con id {id}.");
                }

                var productDto = _mapper.Map<ProductDto>(product);

                return Ok(productDto);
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
        [Consumes("multipart/form-data")]
        public IActionResult CreateProduct([FromForm] CreateProductDto createProductDto)
        {
            if (createProductDto == null)
            {
                return BadRequest(ModelState);
            }

            if (_productRepository.ProductExists(createProductDto.Name))
            {
                ModelState.AddModelError("CustomError", "El producto que desea crear ya existe.");
                return BadRequest(ModelState);
            }

            if (!_categoryRepository.CategoryExists(createProductDto.CategoryId))
            {
                ModelState.AddModelError("CustomError", $"La categoría con el id {createProductDto.CategoryId} no existe.");
                return BadRequest(ModelState);
            }

            var product = _mapper.Map<Product>(createProductDto);

            // Agregando imagen
            if (createProductDto.ImageFile != null)
            {
                UploadProductImage(createProductDto, product);
            }
            else
            {
                product.ImageUrl = "https://placehold.co/300x200";
            }

            if (!_productRepository.CreateProduct(product))
            {
                ModelState.AddModelError("CustomError", $"Algo salió mal, no se pudo crear el producto {product.Name}.");
                return StatusCode(500, ModelState);
            }

            var createdProduct = _productRepository.GetProduct(product.Id);
            var productDto = _mapper.Map<ProductDto>(createdProduct);

            return CreatedAtRoute("GetProduct", new { id = productDto.Id }, productDto);
        }

        [HttpGet("searchProductsByCategory/{categoryId:int}", Name = "GetProductsForCategory")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult GetProductsForCategory(int categoryId)
        {
            var productsByCategory = _productRepository.GetProductsForCategory(categoryId);
            if (productsByCategory.Count == 0)
            {
                return NotFound($"Los productos con la categoría {categoryId} no existe.");
            }

            var productDto = _mapper.Map<List<ProductDto>>(productsByCategory);
            return Ok(productDto);
        }

        [HttpGet("searchProductsByNameOrDescription/{nameOrDescription}", Name = "GetProductsForNameOrDescription")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult GetProductsForNameOrDescription(string nameOrDescription)
        {
            var productsByNameOrDescription = _productRepository.SearchProduct(nameOrDescription);
            if (productsByNameOrDescription.Count == 0)
            {
                return NotFound($"Los productos con el nombre o descripción '{nameOrDescription}' no existen.");
            }

            var productDto = _mapper.Map<List<ProductDto>>(productsByNameOrDescription);
            return Ok(productDto);
        }

        [HttpPatch("buyProduct/{name}/{quantity:int}", Name = "BuyProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult BuyProduct(string name, int quantity)
        {       
            if (string.IsNullOrEmpty(name))
            {
                return NotFound($"El nombre de producto '{name}' no es válido.");
            } 

            if (quantity <= 0)
            {
                return BadRequest($"La cantidad {quantity} no es válida.");
            }

            var foundProduct = _productRepository.ProductExists(name);
            if (!foundProduct)
            {
                return NotFound($"El producto con el nombre '{name}' no existe.");
            }

            if (!_productRepository.BuyProduct(name, quantity))
            {
                ModelState.AddModelError("CustomError", $"No se pudo comprar el producto '{name}', o la cantidad es mayor que la disponibilidad.");
                return BadRequest(ModelState);
            }

            return Ok($"Se compraron {quantity} {(quantity > 1 ? "unidades" : "unidad")} del producto '{name}'");
        }

        
        [HttpPut("{productId:int}", Name = "UpdateProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Consumes("multipart/form-data")]
        public IActionResult UpdateProduct(int productId, [FromForm] UpdateProductDto updateProductDto)
        {
            if (updateProductDto == null)
            {
                return BadRequest(ModelState);
            }

            if (!_productRepository.ProductExists(productId))
            {
                ModelState.AddModelError("CustomError", "El producto que desea actualizar no existe.");
                return BadRequest(ModelState);
            }

            if (!_categoryRepository.CategoryExists(updateProductDto.CategoryId))
            {
                ModelState.AddModelError("CustomError", $"La categoría con el id {updateProductDto.CategoryId} no existe.");
                return BadRequest(ModelState);
            }

            var product = _mapper.Map<Product>(updateProductDto);
            product.Id = productId;

            UploadProductImage(updateProductDto, product);

            if (!_productRepository.UpdateProduct(product))
            {
                ModelState.AddModelError("CustomError", $"Algo salió mal, no se pudo actualizar el producto {product.Name}.");
                return StatusCode(500, ModelState);
            }

            return NoContent();
        }

        private void UploadProductImage(dynamic productDto, Product product)
        {
            // Agregando imagen
            if (productDto.ImageFile != null && productDto.ImageFile.Length > 0)
            {
                string fileName = product.Id + Guid.NewGuid().ToString() + Path.GetExtension(productDto.ImageFile.FileName);

                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "ProductsImages");
                if (!Directory.Exists(imagesFolder))
                {
                    Directory.CreateDirectory(imagesFolder);
                }

                var filePath = Path.Combine(imagesFolder, fileName);
                FileInfo file = new FileInfo(filePath);
                if (file.Exists)
                {
                    file.Delete();
                }

                // Crea el archivo en la ruta especificada y copia el contenido del archivo subido
                using var fileStream = new FileStream(filePath, FileMode.Create);
                productDto.ImageFile.CopyTo(fileStream);

                var baseUrl = $"{HttpContext.Request.Scheme}://{HttpContext.Request.Host.Value}{HttpContext.Request.PathBase.Value}";
                product.ImageUrl = $"{baseUrl}/ProductsImages/{fileName}";
                product.ImageUrlLocal = filePath; // Guardar la ruta local del archivo en el producto
            }
            else
            {
                product.ImageUrl = "https://placehold.co/300x200";
            }
        }

        [HttpDelete("{productId:int}", Name = "DeleteProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public IActionResult DeleteProduct(int productId)
        {
            if (productId == 0)
            {
                return BadRequest(ModelState);
            }

            var product = _productRepository.GetProduct(productId);
            if (product == null)
            {
                ModelState.AddModelError("CustomError", "El producto que desea eliminar no existe.");
                return BadRequest(ModelState);
            }

            if (!_productRepository.DeleteProduct(product))
            {
                ModelState.AddModelError("CustomError", $"Algo salió mal, no se pudo eliminar el producto {product.Name}.");
                return StatusCode(500, ModelState);
            }

            return NoContent();
        }
    }
}
