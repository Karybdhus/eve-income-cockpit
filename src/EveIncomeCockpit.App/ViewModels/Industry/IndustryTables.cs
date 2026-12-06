using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Industry;

/// <summary>The job list, newest start first.</summary>
public sealed class IndustryJobsTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<IndustryJobRowViewModel>("industry.jobs", layout);

/// <summary>The blueprint library by name.</summary>
public sealed class BlueprintTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<BlueprintRowViewModel>("industry.library", layout);

/// <summary>Sold output per product, most profitable first.</summary>
public sealed class ProductTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<ProductRowViewModel>("industry.products", layout);
