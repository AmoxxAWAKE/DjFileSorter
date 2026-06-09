# Copilot Instructions

## Projektrichtlinien
- User prefers replacing MessageBox in ViewModels with IDialogService, using dispatcher-protected logging/reporting, and prefers DI/testable ViewModels (mock IDialogService). Wants optional IDispatcher extraction and removal of parameterless MainViewModel constructor.
- User requested removal of the debug MessageBox in MainViewModel.ExecuteBrowse to avoid a loop; prefer no debug MessageBox popups in that method.