using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeMirror.Core.Models;


namespace TimeMirror.Infrastructure.Configurations
{
    public class TaskSessionConfiguration : IEntityTypeConfiguration<TaskSession>
    {
        public void Configure(EntityTypeBuilder<TaskSession> builder)
        {
            builder.HasKey(s => s.SessionID);

            builder.HasMany(s => s.Activities)
                   .WithOne(a => a.Session)
                   .HasForeignKey(a => a.SessionID)
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.ClientSetNull);
        }
    }
}