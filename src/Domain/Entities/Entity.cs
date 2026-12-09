namespace Domain.Entities
{
    // Base class for entities: every entity has a Guid id and is equal to another entity with the same id.
    public abstract class Entity
    {
        public Guid Id { get; protected set; }

        protected Entity()
        {
            Id = Guid.NewGuid();
        }

        public override bool Equals(object? obj)
            => obj is Entity other && Id == other.Id;

        public override int GetHashCode()
            => Id.GetHashCode();
    }

    // Base class for aggregate roots: the entities that are loaded and saved as a whole through their own ports.
    public abstract class AggregateRoot : Entity
    {
    }
}
