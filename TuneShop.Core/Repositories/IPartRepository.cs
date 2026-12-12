using TuneShop.Core.Enums;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Repositories
{
    // The parts the shop sells.
    public interface IPartRepository
    {
        IReadOnlyList<Part> GetAll();
        IReadOnlyList<Part> GetByCategory(PartCategory category);
        Part? GetById(int id);
        void Add(Part part);
        void Update(Part part);
        void Delete(int id);
    }
}
