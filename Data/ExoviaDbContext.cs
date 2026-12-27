
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Exovia.Models;

namespace Exovia.Data
{
    public class ExoviaDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
    {
        public ExoviaDbContext(DbContextOptions<ExoviaDbContext> options)
            : base(options)
        {
        }

        public DbSet<StudentProfile> StudentProfiles { get; set; }

        public DbSet<SkillCategory> SkillCategories { get; set; }

        public DbSet<Skill> Skills { get; set; }

        public DbSet<Verification> Verifications { get; set; }

        public DbSet<LearningRequest> LearningRequests { get; set; }

        public DbSet<Message> Messages { get; set; }

        public DbSet<Feedback> Feedbacks { get; set; }

        public DbSet<Report> Reports { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Student Profile - User
            builder.Entity<StudentProfile>()
                .HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<StudentProfile>(p => p.UserId);

            // Skill - Category
            builder.Entity<Skill>()
                .HasOne(s => s.Category)
                .WithMany()
                .HasForeignKey(s => s.SkillCategoryId);

            // Skill - User
            builder.Entity<Skill>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId);

            // Verification - User
            builder.Entity<Verification>()
                .HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId);


            // Verification - Skill
            builder.Entity<Verification>()
                .HasOne(v => v.Skill)
                .WithOne(s => s.Verification)
                .HasForeignKey<Verification>(v => v.SkillId)
                .OnDelete(DeleteBehavior.NoAction);


            // Learning Request - Sender
            builder.Entity<LearningRequest>()
                .HasOne(r => r.Sender)
                .WithMany()
                .HasForeignKey(r => r.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Learning Request - Receiver
            builder.Entity<LearningRequest>()
                .HasOne(r => r.Receiver)
                .WithMany()
                .HasForeignKey(r => r.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            // Message - Sender
            builder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Message - Receiver
            builder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany()
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            // Message - Learning Request
            builder.Entity<Message>()
                .HasOne(m => m.LearningRequest)
                .WithMany()
                .HasForeignKey(m => m.LearningRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            // Feedback - Reviewer
            builder.Entity<Feedback>()
                .HasOne(f => f.Reviewer)
                .WithMany()
                .HasForeignKey(f => f.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Feedback - Reviewed Student
            builder.Entity<Feedback>()
                .HasOne(f => f.ReviewedStudent)
                .WithMany()
                .HasForeignKey(f => f.ReviewedStudentId)
                .OnDelete(DeleteBehavior.Restrict);


            // Feedback - Learning Request
            builder.Entity<Feedback>()
                .HasOne(f => f.LearningRequest)
                .WithMany()
                .HasForeignKey(f => f.LearningRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate feedback from the same student
            // for the same exchange request
            builder.Entity<Feedback>()
                .HasIndex(f => new { f.LearningRequestId, f.ReviewerId })
                .IsUnique();

            // Report - Reporter
            builder.Entity<Report>()
                .HasOne(r => r.Reporter)
                .WithMany()
                .HasForeignKey(r => r.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);

            // Report - Reported User
            builder.Entity<Report>()
                .HasOne(r => r.ReportedUser)
                .WithMany()
                .HasForeignKey(r => r.ReportedUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Notification - User
            builder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId);
        }
    }
}
