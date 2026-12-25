namespace Domain.Entities
{
    public class RefreshToken:Entity
    {
        private RefreshToken(Guid id) : base(id) { }

        public string Token { get; private set; } = string.Empty;
        public DateTime ExpiresOn { get; private set; }
        public DateTime CreatedOn { get; private set; }
        public DateTime? RevokedOn { get; private set; }

        public bool IsExpired => IsExpiredAt(DateTime.UtcNow);
        public bool IsActive => IsActiveAt(DateTime.UtcNow);

        public bool IsExpiredAt(DateTime utcNow) => utcNow >= ExpiresOn;
        public bool IsActiveAt(DateTime utcNow) => RevokedOn == null && !IsExpiredAt(utcNow);

        public Guid UserId { get; private set; }    
    
        public static RefreshToken Create(Guid userId, DateTime expiresOn, DateTime? utcNow = null)
        {
            return new RefreshToken (Guid.NewGuid())
            {
                Token = Guid.NewGuid().ToString(),
                ExpiresOn = expiresOn,
                CreatedOn = utcNow ?? DateTime.UtcNow,
                UserId = userId,
                RevokedOn = null
                
            };
        }
        public void Revoke(DateTime? utcNow = null)
        {
            RevokedOn = utcNow ?? DateTime.UtcNow;
        }
        
    }
}
