using FluentValidation;
using Lab1_RestAPI.Data.DTOs;

namespace Lab1_RestAPI.Data.Validators
{
    public class DocumentTypeCreateDtoValidator : AbstractValidator<DocumentTypeCreateDto>
    {
        public DocumentTypeCreateDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Назва типу документа є обов'язковою.")
                .MinimumLength(2).WithMessage("Назва типу повинна містити принаймні 2 символи.")
                .MaximumLength(100).WithMessage("Назва типу не повинна перевищувати 100 символів.");

            RuleFor(x => x.Description)
                .MaximumLength(300).WithMessage("Опис не повинен перевищувати 300 символів.");
        }
    }
}