using System.ComponentModel.DataAnnotations;

namespace SteamMatchMaker.Models
{
    public class Game
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string SteamAppId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; }
    }
}