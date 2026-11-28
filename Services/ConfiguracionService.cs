using AppWeb.Models;
using AppWeb.Repositories;
using AppWeb.Validations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AppWeb.Services
{
    public class ConfiguracionService : IConfiguracionService
    {
        private const string CacheKeyConfiguracion = "ConfiguracionEmpresa_Actual";
        private readonly IRepository<ConfiguracionEmpresa> _configRepo;
        private readonly IRepository<Rol> _rolRepo;
        private readonly IRepository<Usuario> _usuarioRepo;
        private readonly IRepository<Producto> _productoRepo;
        private readonly IRepository<Cliente> _clienteRepo;
        private readonly IRepository<Proveedor> _proveedorRepo;
        private readonly IMemoryCache _cache;

        public ConfiguracionService(
            IRepository<ConfiguracionEmpresa> configRepo,
            IRepository<Rol> rolRepo,
            IRepository<Usuario> usuarioRepo,
            IRepository<Producto> productoRepo,
            IRepository<Cliente> clienteRepo,
            IRepository<Proveedor> proveedorRepo,
            IMemoryCache cache)
        {
            _configRepo = configRepo;
            _rolRepo = rolRepo;
            _usuarioRepo = usuarioRepo;
            _productoRepo = productoRepo;
            _clienteRepo = clienteRepo;
            _proveedorRepo = proveedorRepo;
            _cache = cache;
        }

        public async Task<ConfiguracionEmpresa?> ObtenerActualCacheadaAsync()
        {
            if (_cache.TryGetValue(CacheKeyConfiguracion, out ConfiguracionEmpresa? cached))
                return cached;

            var config = await _configRepo.Query()
                .AsNoTracking()
                .OrderBy(c => c.idConfiguracion)
                .FirstOrDefaultAsync();

            if (config != null)
            {
                _cache.Set(CacheKeyConfiguracion, config, TimeSpan.FromMinutes(10));
            }
            return config;
        }

        public async Task<ConfiguracionEmpresa> ObtenerOCrearActualAsync()
        {
            var config = await _configRepo.Query()
                .OrderBy(c => c.idConfiguracion)
                .FirstOrDefaultAsync();

            if (config != null) return config;

            config = new ConfiguracionEmpresa();
            await _configRepo.AddAsync(config);
            await _configRepo.SaveChangesAsync();
            _cache.Remove(CacheKeyConfiguracion);
            return config;
        }

        public async Task GuardarAsync(ConfiguracionEmpresa model)
        {
            var config = await _configRepo.Query()
                .OrderBy(c => c.idConfiguracion)
                .FirstOrDefaultAsync();

            if (config == null)
            {
                model.razonSocial = model.razonSocial.Trim();
                model.ruc = model.ruc.Trim();
                model.direccion = model.direccion?.Trim();
                model.telefono = model.telefono?.Trim();
                model.logoUrl = string.IsNullOrWhiteSpace(model.logoUrl) ? null : model.logoUrl.Trim();
                model.moneda = model.moneda.Trim();
                model.serieBoleta = model.serieBoleta.Trim();
                model.serieFactura = model.serieFactura.Trim();
                model.correo = string.IsNullOrWhiteSpace(model.correo) ? null : model.correo.Trim();
                model.mensajePie = string.IsNullOrWhiteSpace(model.mensajePie) ? null : model.mensajePie.Trim();
                model.fechaActualizacion = ValidationHelper.AhoraPeru();
                await _configRepo.AddAsync(model);
            }
            else
            {
                config.razonSocial = model.razonSocial.Trim();
                config.ruc = model.ruc.Trim();
                config.direccion = model.direccion?.Trim();
                config.telefono = model.telefono?.Trim();
                config.logoUrl = string.IsNullOrWhiteSpace(model.logoUrl) ? null : model.logoUrl.Trim();
                config.moneda = model.moneda.Trim();
                config.igv = model.igv;
                config.serieBoleta = model.serieBoleta.Trim();
                config.serieFactura = model.serieFactura.Trim();
                config.correo = string.IsNullOrWhiteSpace(model.correo) ? null : model.correo.Trim();
                config.mensajePie = string.IsNullOrWhiteSpace(model.mensajePie) ? null : model.mensajePie.Trim();
                config.fechaActualizacion = ValidationHelper.AhoraPeru();
                _configRepo.Update(config);
            }

            await _configRepo.SaveChangesAsync();
            _cache.Remove(CacheKeyConfiguracion);
        }

        public async Task<ResumenSistemaDto> ObtenerResumenSistemaAsync()
        {
            return new ResumenSistemaDto(
                await _rolRepo.Query().CountAsync(r => r.estado),
                await _usuarioRepo.Query().CountAsync(u => u.estado),
                await _productoRepo.Query().CountAsync(p => p.estado),
                await _clienteRepo.Query().CountAsync(c => c.estado),
                await _proveedorRepo.Query().CountAsync(p => p.estado)
            );
        }
    }
}
