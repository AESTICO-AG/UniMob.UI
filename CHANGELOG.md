# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). From 1.0.0 onward
this package follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

`package.json` already carries 1.0.0, the version this section will be released as. Give this
section that version and its date in the commit that tags the release, and open a new
`[Unreleased]` section above it for what follows.

The first release on this fork's own version line, and the first with a public API worth promising
to keep.

The numbers before it were bumped by hand and never documented. Upstream stopped at `0.7.0`; this
fork continued to `0.15.0` without release notes, so nothing before 1.0.0 is a version with a
promise attached. History before 1.0.0 lives in git, not here.

### Stability

`UniMob.UI`, `UniMob.UI.Widgets`, `UniMob.UI.Rendering`, `UniMob.UI.Navigation`, and the frame clock
`UniMob.Zone` are the public API and follow semantic versioning.

`UniMob.UI.Testing` is a consumable assembly rather than a test assembly, and follows semantic
versioning with the rest of the public API.

`UniMob.UI.Internal`, `UniMob.UI.Internal.Views` and `UniMob.UI.Diagnostics` are the extension
surface. They are public on purpose, so that a consumer can write its own views and diagnostics, but
they are not covered by the version promise and may change in a minor release.

### Added

- `StatefulBuilder<TState>`, a builder that owns one piece of local state, and the
  `StatefulWidgetBuilder<TState>` delegate it takes. `Builder` covers a subtree built from a
  closure; this covers the same thing when that subtree needs a value of its own, without declaring
  a widget and a state class for one flag. The builder receives the current value and a setter that
  replaces it. `InitialValue` seeds the state on the first build only; a different `Key` replaces
  the state and seeds it again.
- View registration is public, so a view can be declared in source from any assembly instead of
  shipping a prefab under `Resources/`: `IViewFactory`, `RegisterViewFactoryAttribute`,
  `RegisterComponentViewFactoryAttribute`, `RegisterCustomViewFactoryAttribute`, and
  `WidgetViewReference.Registered(name)` to point a widget at one.
- `IPositionedState` and `IFlexibleState`. Taking part in a `ZStack` or a flex is a contract a state
  answers, so a widget declared outside this package can do both. `RenderZStack` and `RenderFlex`
  previously matched on the framework's own concrete state types and nothing else could join.
- `Navigator.OfOrNull`, which answers `null` where `Navigator.Of` throws.
- `Runtime/csc.rsp`, so the package compiles with its own `-langversion:preview -nullable` rather
  than inheriting whatever the consuming project happens to set. Cloned on its own it now builds the
  same way it does inside a project.
- A csharpier check in CI, and a `.config/dotnet-tools.json` pinning the version it runs.
- **`UniMob.UI.Testing`**, so an app can build widget tests against the same machinery this package
  tests itself with. `TestZone` is a frame clock a test drives by hand -- `Pump`, `PumpFrames`,
  `PumpFor`, and a `Settle` that asks whether anything is left to do rather than counting quiet
  frames. `TestHarness` mounts and lays out a widget with no GameObject involved.
  `RecordingReporter` and `RecordingErrors` capture layout issues and faults for the length of a
  scope. `WidgetSnapshotter` renders a widget tree to a PNG by mounting it the
  way `UniMobUI.RunApp` mounts any tree, and fails the capture when a font cannot draw a
  character the tree asks for. The assembly is constrained to `UNITY_INCLUDE_TESTS`, so none of
  it reaches a player build.
- **`UniMobError`**, the one place an exception caught on a caller's behalf is reported, mirroring
  `UniMobDiagnostics`: `IErrorReporter`, `UniMobFault`, and an `Override` that restores the previous
  reporter when its scope is disposed. An app can route faults to its own crash reporting.
- `Zone` is public, and a ticker registered with it receives the seconds since the last frame.
- `Zone.RunningAnimations`, the count of tickers that exist because something is moving. A hosted
  tree always has `UniMobDeviceWidget`'s screen poll registered, so "is a ticker registered" cannot
  answer whether the UI is idle. This can, which is what lets a consumer drive a frame-rate policy
  from the clock rather than guessing from input. `AddTicker` still registers a polling ticker and
  is not counted; the animation layer registers through an internal `AddAnimationTicker`.
- `CONTEXT.md`, which defines the words this package uses in a specific sense and records the order
  the frame drivers run in.
- **`Overlay` and `OverlayEntry`**, a layer of independently-lived entries drawn over a child and
  reached through `Overlay.Of(context)`. A `Navigator` with the stack replaced by a set and the
  modality moved onto the entry: entries are ordered by insertion, each removable on its own, an
  entry dies with the state that inserted it, and the layer installs no raycast target of its own.
  `IOverlayState` and `RenderOverlay` come with it.
- `RectPadding.Zero`.
- `ScrollToPosition.Nearest`, which scrolls the least distance that shows a whole item and leaves a
  list alone whose item is already fully in view.
- `ScrollList.Padding`, the inset `ScrollGrid` already had. It is part of the scrollable content
  rather than a frame around the viewport: the leading inset scrolls away with the first item, the
  trailing one is reachable at the end of the scroll range, and the cross-axis inset narrows the
  items instead of clipping them.
- **`Scrollbar`**, a scrollbar bound to a `ScrollController` and placed by the caller: over the list
  in a `ZStack` with a `Positioned`, or beside it in a `Row`. The thumb is draggable, a tap on the
  track pages by one viewport toward the tap (`PageOnTrackTap`), and `ScrollbarVisibility` picks
  between a bar that is always up and one that fades out after `FadeDelay` once the list stops
  (`WhileScrolling`, the default). The thumb is a widget (`Thumb`), so an app styles it with the
  widgets it already has. `IScrollbarState` and `RenderScrollbar` come with it.
- `IScrollableWidget`, implemented by `ScrollList` and `ScrollGrid`: the controller a caller gave a
  scrollable, and its axis, read off a widget that is already built. A wrapper that draws something
  over a scrollable it did not build reads it to follow the same controller along the same axis.
- `ScrollMetrics` and, on `ScrollController`, `Metrics`, `IsAttached` and `JumpTo(pixelOffset)`.
  `Metrics` is the attached scrollable's offset, content extent and viewport extent along its axis,
  derived reactively from the list's own layout and `null` until something is attached and laid
  out; an observer created before the list mounts wakes when it does. `JumpTo` moves the list to a
  pixel offset at once, stopping any running `ScrollTo` animation and any ScrollRect inertia.
  Attaching a second scrollable to one controller is reported as a fault instead of going unnoticed.
- `GestureDetector.OnDragStart` and `OnDragEnd`, the two ends of the drag whose middle
  `OnDragUpdate` already reported.

### Changed

Every entry in this section is a breaking change.

- **One layout system.** Ten widget names existed in both `UniMob.UI.Widgets` and `UniMob.UI.Layout`
  with different sizing behaviour, so a stray `using` picked the wrong one and failed as a
  wrong-sized box rather than a compile error. `UniMob.UI.Layout` is gone and each name now resolves
  to exactly one type.
- **`ConstrainedBuilderDelegate<T>` is now `ConstrainedWidgetBuilder<TWidget>`.** It was the only
  builder delegate in the package named `...Delegate` rather than `...Builder`, and the only one
  whose type parameter was not named for what it produces.
- **A widget owns its state.** `Widget.CreateState()` returns a non-null `State` and
  `StatefulWidget.CreateState()` is abstract, so a widget that never declares its state fails to
  compile rather than at first mount. Null previously meant "ask an ancestor for one", which made
  every inflation branch on a case the signature could not rule out.
- **Namespaces name what they hold.** Widgets are in `UniMob.UI.Widgets`, render objects and
  `LayoutConstraints` in `UniMob.UI.Rendering`, `Navigator`/`Route` in `UniMob.UI.Navigation`,
  views in `UniMob.UI.Internal.Views`, pooling and view loading under `UniMob.UI.Internal`.
  `ViewPanel` stays in `UniMob.UI`. Render objects are no longer reached through a path containing
  `Internal`, which they never were.
- **State contracts live in `UniMob.UI`.** Every `I*State` is in the root namespace, which every
  sub-namespace reaches without a using directive. The enums and payload types those contracts
  expose moved with them: `FlexFit`, `ImageFit`, `HorizontalTextAlignment`, and `GestureDetails`,
  `TapDetails`, `PointerDetails`, `DragDetails`.
- **Widget properties are `init`-only**, `Key` included. Object initializers are unaffected;
  assigning to a widget after construction no longer compiles.
- **Null contracts are in the type system.** Nullable reference types replace the `[CanBeNull]` and
  `[NotNull]` annotations (90 of them) that used to carry the contract.
- **`NavigatorState.Pop()` returns void.** Every caller popped for the effect, and a discarded
  `Route` reads to the compiler as a forgotten await.
- **A ticker takes its delta.** `Zone.AddTicker` and `RemoveTicker` take `Action<float>` rather than
  `Action`, as Flutter's `Ticker` does, so a ticker no longer reads the clock itself.
- **The frame drivers have a pinned order.** `ZoneDriver` carries `[DefaultExecutionOrder(-1000)]`,
  which pins the order the zone and the atom scheduler already ran in rather than leaving it to
  component registration.
- **`Navigator.Of` lost its `nullOk` parameter.** Use `OfOrNull`.
- **Registered views are named, not prefixed.** The `$$_` sigil on `WidgetViewReference.Resource`
  paths is retired in favour of `WidgetViewReference.Registered`, so registered names and
  `Resources/` paths no longer share one string space.
- **`Text` builds its view in source** instead of loading `Resources/Layout/UniMob.Text`.
- **Minimum Unity is 6000.3**, corrected from a `2019.3` floor the package had long since left.
  Dependencies move with it: `com.codewriter.unimob` 2.6.0, `com.unity.addressables` 2.9.0,
  `com.unity.textmeshpro` 5.0.0. `com.codewriter.unimob` 2.6.0 is a build of the
  [AESTICO-AG/UniMob](https://github.com/AESTICO-AG/UniMob) fork (upstream is at 2.5.0); it adds
  `AtomScheduler.HasPendingWork`, which is what lets a test ask the reactive graph whether it still
  has queued work.

### Removed

- The bottom-up layer the Flutter-style system replaced: `WidgetSize`, `IState.Size`,
  `ViewState.CalculateSize()` and `RenderLegacy`. A leaf widget that does not override
  `CreateRenderObject` now throws instead of silently becoming a legacy one, which is what made the
  old system the default.
- Widgets with a modern equivalent or no working implementation: `UnPositionedStack`, `GridFlow`,
  `ScrollGridFlow`, `HorizontalScrollGridFlow` (use `ScrollGrid`, which is axis-aware),
  `VerticalSplitBox` (`Column` with `Expanded`), `UniMobText`, `UniMobButton`, and
  `DismissibleDialog`, which asked `Resources` for a path that did not match the asset on disk and
  so had never loaded.
- `Route.GetAwaiter()`, deprecated in favour of `PopTask` and `PushTask`. Awaiting a route directly
  no longer compiles.
- `Resources/Layout/UniMob.Text.prefab`. `Resources/Layout/UniMob.ScrollList.prefab` remains: a
  `ScrollRect` root with its `Content` child wired into `ScrollRect.content`.
- `UniMob.UI.DevTools.WidgetCapture`, and with it the `UniMob.UI.DevTools` namespace. Rendering a
  widget tree to a PNG is a test-harness job, and doing it from `Runtime` is what gave it a frame
  count for a settle. `WidgetSnapshotter` in the `UniMob.UI.Testing` assembly (namespace
  `UniMob.UI.Tests`) replaces it.
- The state registry: `StateProvider`, `IStateProvider`, `IStateProviderSource` and
  `StateProviderWidget`. It deferred the choice of which `State` backs a widget to a type-keyed
  registry, but every injection point took the concrete `StateProvider`, so a consumer's own
  `IStateProvider` could not reach a tree. The decision worth deferring is what a state can reach,
  which is what ancestor lookup already answers. `Widget.CreateState(StateProvider)` goes with it,
  `UniMobUI.RunApp` and `UniMobDeviceWidget` lose their provider parameter, and
  `UniMobUIApp.StateProvider` is gone.

### Fixed

- `UniMobDeviceState.SafeArea` kept the padding converted with the canvas scale of the frame the
  screen changed on. A script that retunes the `CanvasScaler` after a turn (switching
  `matchWidthOrHeight` between portrait and landscape) runs after the zone's tickers, so the padding
  was converted with the old match and never again: on a 2424x1080 landscape screen the safe-area
  inset came out about 6% too wide until the next turn. The padding is now converted again whenever
  `Scale` changes.
- An `AnchoredBox` child opening east or west of its anchor (`FlipToFit` horizontal, keep-inside on,
  `TargetAnchor` and `ChildAnchor` on opposite vertical edges) was offered the whole frame's width,
  so one too wide for either side was slid back inside over the anchor it points at. It is now
  offered at most the room on the wider side of the anchor, less the offset and the padding, and
  content that wraps fits there. `MatchAnchorWidth`, a vertical flip, and an anchor whose wider side
  is under half the frame's usable width keep the frame as the bound.
- A watched `GlobalGeometry` (every `AnchoredBox`, and every observer of a `WidgetGeometryKey`) kept
  `AtomScheduler.HasPendingWork` true for as long as it was watched, so `Zone.IsQuiescent` never came
  true while a popup menu or a callout was open. The box was invalidated at the end of every frame
  and re-measured on the next one, moved or not. `WidgetGeometryTicker` now re-measures each watched
  box itself and invalidates it only when it moved or resized; a follower still catches a move on
  the next frame.
- A lazy `ScrollList` or `ScrollGrid` whose items differ in size lost items from the viewport as it
  was scrolled down, up to showing none at all. The items to build were picked by dividing the
  offset by the average item size, while the items were placed by their measured sizes, so a run of
  tall items followed by a run of short ones (or the reverse) put the built items outside the
  viewport, and no later layout pass brought them back. The items are now picked through the same
  measured sizes they are placed with, and a layout pass builds further items until the viewport and
  its cache extent are covered.
- A lazy `ScrollList` or `ScrollGrid` kept showing the old item when a change read only inside
  `ItemBuilder` replaced or reordered the items in view without moving the window: the view was handed
  the previous, already disposed `State`, so the row rendered empty until the next scroll.
- One row of a `ScrollList` or `ScrollGrid` whose view could not be rendered took every row after it
  off screen, for as long as it stayed in view. The row is now reported as a fault against its own
  state and skipped (`ViewMapperRenderScope.TryRenderItem`), and the rows after it keep their views.
- A `VirtualizationCacheExtent` large enough to overflow an `int` when divided by a fixed item extent
  selected a single item instead of the whole list.
- A `ScrollList` or `ScrollGrid` scrolled down whose content then shrank below the viewport, or
  under the offset it was scrolled to, showed no items until the next scroll: the controller kept the
  old offset and the window was built for it. Layout now uses the offset clamped to the content, and
  the controller takes the clamped offset on the next frame, so growing the content again does not
  jump back.
- `ScrollController.NormalizedValue` always read 0, because nothing wrote it. It is now computed
  from `Metrics`: 0 at the top, 1 at the end of the scrollable range, and 0 while there is nothing
  to scroll.
- A lazy `ScrollList` or `ScrollGrid` asked to scroll to an index at or past the count it was last laid
  out for scrolled to the top. That is the index a `KeyToIndexResolver` answers for an item the source
  has gained a frame before the list rebuilds. Such an index is now placed by the same estimate as any
  unbuilt item, and the scrollable range reaches it.
- `ScrollListView.AnimateScrollTo` invoked an easing that every caller down the chain defaults to
  null, so a plain `ScrollTo` threw on the first frame of the animation. It now eases linearly.
- `ScrollListView.Awake` built its view mapper against `contentRoot` before resolving it, so the
  fallback path parented every child to whatever the prefab left null.
- `PrefabViewLoader` looked a prefab up in its cache before the null check written for it, so a null
  prefab threw out of the dictionary instead of reaching the message.
- `PooledViewMapper` and `RenderText` turned a loader that answered null into a null dereference a
  line later, with the reference no longer in hand to name.
- `RenderIntrinsicSize` dereferenced a child it is not guaranteed, and re-declared the two intrinsic
  hooks its base already answers with a null guard.
- `RouteOfT` read the type of a null value while reporting a value it could not cast.
- `LayoutTextView.Awake` was private and hid `UIBehaviour.Awake` rather than overriding it.
- `RenderZStack` cast a positioned child's widget to `Positioned` after matching on its state type.
  The cast is gone along with the type test.
- Measuring text, resolving a registered view and mounting a navigator all required play mode, for
  three separate reasons: `Object.DontDestroyOnLoad`, which throws outside it; a view loader built
  only by a `[RuntimeInitializeOnLoadMethod]`, so it was null in the editor; and a frame clock that
  existed only while playing. The package's own suite is EditMode now, and an app's widget tests can
  be.
- The registered-view cache returned a view whose GameObject had been destroyed, which fails
  silently and permanently because nothing rebuilds it.
- `Tests/Shared` shipped into player builds, carrying no define constraint while documenting that no
  test helper does.
- `ScrollList` reconciled its lazy window by slot, so a keyed item inserted, removed or reordered
  above the window deactivated and re-inflated every visible state. A keyed widget now claims the
  state carrying its key wherever it was built; an unkeyed one claims only its own slot; a duplicate
  key falls back to the slot.
- A remounted `ScrollList` applied its remembered offset before its content had a size, so a
  scrolled list came back empty until the first scroll. The view re-syncs the `ScrollRect` onto the
  controller whenever it resizes the content.
- A `GestureDetector` handling a tap now also takes the pointer press, so a tap never presses a
  `Button` wrapping it; a drag-only detector claims nothing.
- Two `ScrollList` or `ScrollGrid` children with the same `Key` threw out of a dictionary mid-build.
  The duplicate is now reported through `UniMobError` and the scrollable builds empty for that pass.
- `LayoutTextView` reassigned `textStyle` on every render, which marks a TextMeshPro object dirty
  unconditionally, and re-measured for the overflow diagnostic on every render. Both now happen only
  when something changed.
- The text measurer and the view-template root are `HideAndDontSave` and `DontDestroyOnLoad`, like
  `WidgetGeometryTicker`, so they stay out of the scene and out of the save.
- A `Text` emptied of a styled value got its old words back on the next device rotation, or any
  other canvas scale change of more than 20%. TextMeshPro clears an emptied text by detaching its
  meshes and leaves the glyphs inside them, and its scale update re-attaches them as they are,
  guarded only by the parse buffer starting with a terminator, which a styled string never does.
  `UniMobTextMeshProBehaviour.ClearMesh` now discards the geometry as well.
- A `Text` whose style nests another `<style>` could show that tag as literal text, and lose the
  nested style, when its view had last shown a text cut off by Ellipsis or Truncate inside
  `<noparse>`. TextMeshPro leaves its no-parse flag set after such a cut, and the next parse applies
  the text style before clearing it. `UniMobTextMeshProBehaviour` now clears the flag after every
  layout pass, which also covers the shared text measurers.
