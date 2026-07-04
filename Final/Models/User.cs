using System.ComponentModel.DataAnnotations;

namespace SteamMatchMaker.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string SteamId { get; set; }

        [Required]
        [MaxLength(50)]
        public string Nickname { get; set; }

        public int? Age { get; set; }

        [MaxLength(50)]
        public string? DiscordId { get; set; }

        [MaxLength(200)]
        public string? SteamProfileUrl { get; set; }

        public ICollection<UserGamePreference> GamePreferences { get; set; }
    }
}