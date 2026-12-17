using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Suppliers
{
    /// <summary>Проверяет команды управления поставщиками и передаёт их репозиторию.</summary>
    public sealed class SupplierService : ISupplierService
    {
        private readonly ISupplierRepository repository;

        public SupplierService(ISupplierRepository repository)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            this.repository = repository;
        }

        public IList<SupplierRecord> GetAll()
        {
            return repository.GetAll();
        }

        public void CreateSupplier(string name, string phone, string email)
        {
            repository.Create(CreateValidatedRecord(0, name, phone, email));
        }

        public void UpdateSupplier(SupplierRecord original, string name, string phone, string email)
        {
            if (original == null) throw new ArgumentNullException("original");
            if (original.SupplierId <= 0) throw new ArgumentOutOfRangeException("original");

            SupplierRecord updated = CreateValidatedRecord(original.SupplierId, name, phone, email);
            if (SameValues(original, updated)) return;
            repository.Update(original, updated);
        }

        public void DeleteSupplier(int supplierId)
        {
            if (supplierId <= 0) throw new ArgumentOutOfRangeException("supplierId");
            repository.Delete(supplierId);
        }

        private static SupplierRecord CreateValidatedRecord(int supplierId, string name, string phone, string email)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Укажите название поставщика.", "name");

            string normalizedEmail = NormalizeOptional(email);
            if (normalizedEmail != null && (normalizedEmail.IndexOf('@') < 1 || normalizedEmail.IndexOf(' ') >= 0))
                throw new ArgumentException("Некорректный адрес электронной почты.", "email");

            return new SupplierRecord(supplierId, name.Trim(), NormalizeOptional(phone), normalizedEmail);
        }

        private static string NormalizeOptional(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool SameValues(SupplierRecord first, SupplierRecord second)
        {
            return string.Equals(first.SupplierName, second.SupplierName, StringComparison.Ordinal) &&
                   string.Equals(first.Phone, second.Phone, StringComparison.Ordinal) &&
                   string.Equals(first.Email, second.Email, StringComparison.Ordinal);
        }
    }
}
