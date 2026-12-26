using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.UI.Xaml.Controls;
using DatePicker = Microsoft.Maui.Controls.DatePicker;

namespace Repro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}

public class App : Application
{
	protected override Window CreateWindow(IActivationState? activationState) => new(new MainPage()) { Width = 800, Height = 600 };
}

public record Trip(DateTime Date);

public class MainPage : ContentPage
{
	const string utcJson = """{"date":"2026-01-02T00:00:00Z"}""";
	const string noZoneJson = """{"date":"2026-01-02T00:00:00"}""";

	// CI sets REPRO_CASE; a run by hand shows the bug case
	static readonly string caseName = Environment.GetEnvironmentVariable("REPRO_CASE") ?? "utc-json";

	public MainPage()
	{
		var json = caseName is "no-z-json" ? noZoneJson : utcJson;
		var trip = JsonSerializer.Deserialize<Trip>(json, JsonSerializerOptions.Web) ?? throw new InvalidOperationException("No trip in the JSON");
		var date = caseName is "workaround" ? DateTime.SpecifyKind(trip.Date, DateTimeKind.Unspecified) : trip.Date;

		var offset = TimeZoneInfo.Local.GetUtcOffset(trip.Date);
		var sign = offset < TimeSpan.Zero ? "-" : "+";
		Log($"start case={caseName} maui={typeof(DatePicker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion} timeZone=\"{TimeZoneInfo.Local.Id}\" offset={sign}{offset:hh\\:mm} utcNowDateKind={DateTime.UtcNow.Date.Kind}");
		Log($"json {json} is read as {Describe(trip.Date)}");

		var observedLabel = new Label { FontSize = 20 };
		var viewModel = new TripViewModel(date);
		viewModel.PropertyChanged += (_, _) => ShowObserved();
		ShowObserved();

		var picker = new DatePicker { HorizontalOptions = LayoutOptions.Start };
		picker.SetBinding(DatePicker.DateProperty, static (TripViewModel model) => model.Date, BindingMode.TwoWay, source: viewModel);

		Content = new VerticalStackLayout
		{
			Padding = 40,
			Spacing = 16,
			Children =
			{
				new Label { Text = "A date is read from JSON into a view model and bound two-way to a DatePicker. Don't touch anything: opening the page is enough." },
				new Label { Text = $"Time zone: {TimeZoneInfo.Local.Id} (UTC{sign}{offset:hh\\:mm}). The bug needs a time zone behind UTC." },
				new Label { Text = $"JSON: {json}" },
				picker,
				new Label { Text = "Expected view model date: 2026-01-02", FontSize = 20 },
				observedLabel
			}
		};

		Loaded += async (_, _) =>
		{
			// Gives the native control time to raise its events
			await Task.Delay(TimeSpan.FromSeconds(3));
			var nativeDate = (picker.Handler?.PlatformView as CalendarDatePicker)?.Date;
			Log($"result viewModel={Describe(viewModel.Date)} control={Describe(picker.Date)} native={nativeDate?.ToString("yyyy-MM-ddTHH:mmzzz", CultureInfo.InvariantCulture)}");
			Log("DONE");
		};

		void ShowObserved()
		{
			var verdict = viewModel.Date.Date == trip.Date.Date ? "OK" : "BUG: the date moved";
			observedLabel.Text = $"Observed view model date: {Describe(viewModel.Date)}. {verdict}";
		}
	}

	public static string Describe(DateTime? date) => date is DateTime value
		? value.ToString("yyyy-MM-dd HH:mm 'Kind='", CultureInfo.InvariantCulture) + value.Kind
		: "null";

	public static void Log(string message)
	{
		// An unpackaged Windows app has no console, so CI passes a file
		if (Environment.GetEnvironmentVariable("REPRO_LOG") is string path)
		{
			File.AppendAllText(path, $"REPRO {message}{Environment.NewLine}");
		}
	}
}

public sealed class TripViewModel(DateTime date) : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	public DateTime Date
	{
		get;
		set
		{
			MainPage.Log($"view model Date is set: {MainPage.Describe(field)} -> {MainPage.Describe(value)}");
			field = value;
			PropertyChanged?.Invoke(this, new(nameof(Date)));
		}
	} = date;
}
