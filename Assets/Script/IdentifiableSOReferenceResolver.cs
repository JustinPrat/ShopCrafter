using OdinSerializer;

namespace SaveSystem
{
    public class IdentifiableSOReferenceResolver : IExternalStringReferenceResolver
    {
        private readonly IdentifiableSODatabase database;

        public IExternalStringReferenceResolver NextResolver { get; set; }

        public IdentifiableSOReferenceResolver(IdentifiableSODatabase database)
        {
            this.database = database;
        }

        public bool CanReference(object value, out string id)
        {
            if (value is IdentifiableSO identifiable)
            {
                id = identifiable.Guid;
                return !string.IsNullOrEmpty(id);
            }

            id = null;
            return false;
        }

        public bool TryResolveReference(string id, out object value)
        {
            IdentifiableSO asset = database.GetByGuid(id);
            if (asset != null)
            {
                value = asset;
                return true;
            }

            value = null;
            return false;
        }
    }
}