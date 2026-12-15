using FluentValidation;
using Lab1_RestAPI.Data.DTOs;

namespace Lab1_RestAPI.Data.Validators
{
    public class DocumentCreateDtoValidator : AbstractValidator<DocumentCreateDto>
    {
        public DocumentCreateDtoValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Назва документа є обов'язковою.")
                .MaximumLength(150).WithMessage("Назва документа не повинна перевищувати 150 символів.");

            RuleFor(x => x.Content)
                .NotEmpty().WithMessage("Вміст документа не може бути порожнім.");

            RuleFor(x => x.CreatedAt)
                .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Дата створення документа не може бути в майбутньому.");

            RuleFor(x => x.TypeIds)
                .NotNull().WithMessage("Колекція ідентифікаторів типів не може бути null.")
                .Must(ids => ids.Distinct().Count() == ids.Count())
                .WithMessage("Колекція типів не повинна містити дублікатів ідентифікаторів.");
        }
    }
}
