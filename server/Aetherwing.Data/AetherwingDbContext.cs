using Aetherwing.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Data;

public class AetherwingDbContext : DbContext
{
    public AetherwingDbContext(DbContextOptions<AetherwingDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<CharacterStats> CharacterStats => Set<CharacterStats>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<CharacterSkill> CharacterSkills => Set<CharacterSkill>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<CharacterQuest> CharacterQuests => Set<CharacterQuest>();
    public DbSet<BattleLog> BattleLogs => Set<BattleLog>();
    public DbSet<DungeonRecord> DungeonRecords => Set<DungeonRecord>();
    public DbSet<FashionRecord> FashionRecords => Set<FashionRecord>();
    public DbSet<PendingCapture> PendingCaptures => Set<PendingCapture>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>().HasIndex(u => u.Username).IsUnique();

        mb.Entity<Character>().HasIndex(c => c.Name).IsUnique();
        mb.Entity<Character>().HasIndex(c => c.UserId);
        mb.Entity<Character>()
            .HasOne(c => c.Stats).WithOne(s => s.Character)
            .HasForeignKey<CharacterStats>(s => s.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);

        mb.Entity<Pet>().HasIndex(p => p.CharacterId);
        mb.Entity<InventoryItem>().HasIndex(i => new { i.CharacterId, i.SlotIndex }).IsUnique();
        mb.Entity<CharacterSkill>().HasIndex(s => new { s.CharacterId, s.SkillDefId }).IsUnique();
        mb.Entity<CharacterQuest>().HasIndex(q => new { q.CharacterId, q.QuestDefId }).IsUnique();
        mb.Entity<CharacterQuest>().HasIndex(q => new { q.CharacterId, q.Status });
        mb.Entity<BattleLog>().HasIndex(b => b.CharacterId);
        mb.Entity<DungeonRecord>().HasIndex(d => new { d.CharacterId, d.StageDefId }).IsUnique();
        mb.Entity<FashionRecord>().HasIndex(f => new { f.CharacterId, f.FashionDefId }).IsUnique();
        mb.Entity<PendingCapture>().HasIndex(p => p.CharacterId);
    }
}
