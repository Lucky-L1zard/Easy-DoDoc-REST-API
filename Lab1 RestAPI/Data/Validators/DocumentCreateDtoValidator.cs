using FluentValidation;
using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Data.DTOs;
using Microsoft.Extensions.Options;

namespace Lab1_RestAPI.Data.Validators
{
    public class DocumentCreateDtoValidator : AbstractValidator<DocumentCreateDto>
    {
        public DocumentCreateDtoValidator(IOptions<DocumentManagementSettings> settings)
        {
            var maxTypes = settings.Value.MaxTypesPerDocument;

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Назва документа є обов'язковою.")
                .MaximumLength(150).WithMessage("Назва документа не повинна перевищувати 150 символів.");

            RuleFor(x => x.Content)
                .NotEmpty().WithMessage("Вміст документа не може бути порожнім.");

            RuleFor(x => x.CreatedAt)
                .LessThanOrEqualTo(DateTime.UtcNow.AddMinutes(1))
                .WithMessage("Дата створення документа не може бути в майбутньому.");

            RuleFor(x => x.TypeIds)
                .NotNull().WithMessage("Колекція ідентифікаторів типів не може бути null.")
                .Must(ids => ids.Count <= maxTypes)
                .WithMessage($"Кількість типів документа не може перевищувати {maxTypes}.")
                .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("Колекція типів не повинна містити дублікатів ідентифікаторів.");
        }
    }
}
