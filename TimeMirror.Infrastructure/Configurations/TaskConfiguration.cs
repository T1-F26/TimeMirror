using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Models;

namespace TimeMirror.Infrastructure.Configurations
{
    public class TaskConfiguration : IEntityTypeConfiguration<TaskItem>
    {
        public void Configure(EntityTypeBuilder<TaskItem> builder)
        {
            builder.HasKey(t => t.TaskID);

            builder.Property(t => t.CompletionNotes)
                   .HasMaxLength(500);

            builder.HasMany(t => t.Sessions)
                   .WithOne(s => s.Task)
                   .HasForeignKey(s => s.TaskID)
                   .IsRequired()
                   .OnDelete(DeleteBehavior.Cascade);

            builder.Property(t => t.Priority)
                .HasConversion<int>()
                .HasDefaultValue(TaskPriority.Low)
                .IsRequired();
        }
    }
}