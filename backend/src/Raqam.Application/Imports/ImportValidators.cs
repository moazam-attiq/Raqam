using FluentValidation;

namespace Raqam.Application.Imports;

public class UpdateImportRowsRequestValidator : AbstractValidator<UpdateImportRowsRequest>
{
    public const int MaxRowsPerRequest = 5000;

    public UpdateImportRowsRequestValidator()
    {
        RuleFor(x => x.RowIds)
            .NotEmpty()
            .Must(ids => ids is null || ids.Count <= MaxRowsPerRequest)
                .WithMessage($"Choose at most {MaxRowsPerRequest} rows at a time.");

        RuleForEach(x => x.RowIds).NotEqual(Guid.Empty);

        RuleFor(x => x.CategoryId).NotEqual(Guid.Empty).When(x => x.CategoryId.HasValue);

        RuleFor(x => x)
            .Must(x => x.Included.HasValue || x.CategoryId.HasValue || x.ClearCategory)
            .WithName("Request")
            .WithMessage("Choose what to change: include or exclude the rows, or set or clear their category.");

        RuleFor(x => x)
            .Must(x => !(x.CategoryId.HasValue && x.ClearCategory))
            .WithName("Request")
            .WithMessage("Set a category or clear it, not both.");
    }
}

public class ImportRowQueryValidator : AbstractValidator<ImportRowQuery>
{
    public ImportRowQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, ImportRowQuery.MaxPageSize);
    }
}
