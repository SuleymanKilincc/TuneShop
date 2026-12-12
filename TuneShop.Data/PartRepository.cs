using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Enums;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;

namespace TuneShop.Data
{
    public class PartRepository : IPartRepository
    {
        private readonly Func<TuneShopDbContext> _createContext;

        public PartRepository() : this(TuneShopDbContextFactory.Create)
        {
        }

        public PartRepository(Func<TuneShopDbContext> createContext)
        {
            _createContext = createContext;
        }

        // Each part comes back as its own class (Engine, Turbo, ...), not just as a Part.
        // Only parts for sale: the factory parts of the cars are not in this list.
        public IReadOnlyList<Part> GetAll()
        {
            using TuneShopDbContext db = _createContext();
            return db.Parts
                .AsNoTracking()
                .Where(p => EF.Property<int?>(p, PartMapping.StockOwner) == null)
                .OrderBy(p => p.Name)
                .ToList();
        }

        // The category is decided by the class, not stored as a column, so it is filtered here.
        public IReadOnlyList<Part> GetByCategory(PartCategory category)
        {
            return GetAll().Where(p => p.Category == category).ToList();
        }

        public Part? GetById(int id)
        {
            using TuneShopDbContext db = _createContext();
            return db.Parts.AsNoTracking().FirstOrDefault(p => p.Id == id);
        }

        public void Add(Part part)
        {
            using TuneShopDbContext db = _createContext();
            db.Parts.Add(part);
            db.SaveChanges();
        }

        public void Update(Part part)
        {
            using TuneShopDbContext db = _createContext();
            if (!db.Parts.Any(p => p.Id == part.Id))
                throw new InvalidOperationException("Part not found.");

            db.Parts.Update(part);

            // The part object does not know which car it came with; do not wipe that.
            db.Entry(part).Property(PartMapping.StockOwner).IsModified = false;
            db.SaveChanges();
        }

        public void Delete(int id)
        {
            using TuneShopDbContext db = _createContext();
            Part part = db.Parts.Find(id)
                ?? throw new InvalidOperationException("Part not found.");

            db.Parts.Remove(part);
            db.SaveChanges();
        }
    }
}
