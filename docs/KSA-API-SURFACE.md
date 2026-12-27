# KSA API surface

Every external type and member `KSArmory.dll` binds to, read out of its
metadata tables by `tools/api-surface.sh`. **Generated - do not edit.**

This is the checklist for a KSA update: anything here that changed shape in the new
build is a breaking change for this mod, and anything not here cannot be. See the
`upgrade-ksa` skill, which diffs the decompiled sources against exactly this list.

461 types and 1189 members across 12 assemblies.

## BepuUtilities

### BepuUtilities.Memory.BufferPool

- `void .ctor(int, int)`
- `void Clear()`

### BepuUtilities.Symmetric3x3

- `BepuUtilities.Symmetric3x3 Invert(BepuUtilities.Symmetric3x3)`
- `float XX`
- `float YX`
- `float YY`
- `float ZX`
- `float ZY`
- `float ZZ`

## Brutal.Concurrency

### Brutal.Concurrency.Jobs.JobScheduler

- `double GetMaxLastTickTime()`
- `void Wait()`

## Brutal.Core

### Brutal.Bool32

- `bool op_Implicit(Brutal.Bool32)`

### Brutal.ByteSize

- `Brutal.ByteSize Of<1>(Brutal.ElementCount)`
- `Brutal.ByteSize op_Multiply(int, Brutal.ByteSize)`

### Brutal.ByteSize32

- `Brutal.ByteSize32 op_Explicit(int)`
- `Brutal.ByteSize32 op_Implicit(Brutal.ByteSize)`

### Brutal.ByteSize64

- `Brutal.ByteSize64 op_Explicit(int)`
- `Brutal.ByteSize64 op_Explicit(ulong)`

### Brutal.ElementCount

- `Brutal.ElementCount op_Implicit(int)`

### Brutal.Pointers.Ptr

*referenced as a type only*

## Brutal.Glfw

### Brutal.GlfwApi.Glfw

- `string GetKeyName(Brutal.GlfwApi.GlfwKey, int)`

### Brutal.GlfwApi.GlfwButtonAction

*referenced as a type only*

### Brutal.GlfwApi.GlfwCursorMode

*referenced as a type only*

### Brutal.GlfwApi.GlfwKey

*referenced as a type only*

### Brutal.GlfwApi.GlfwKeyAction

*referenced as a type only*

### Brutal.GlfwApi.GlfwModifier

*referenced as a type only*

### Brutal.GlfwApi.GlfwMouseButton

*referenced as a type only*

### Brutal.GlfwApi.GlfwWindow

*referenced as a type only*

## Brutal.ImGui

### Brutal.ImGuiApi.ImColor8

- `Brutal.ImGuiApi.ImColor8 op_Implicit(ref uint)`
- `Brutal.Numerics.float4 AsFloat4()`
- `void .ctor(byte, byte, byte, byte)`

### Brutal.ImGuiApi.ImDrawFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImDrawListExtensions

- `void AddCircle(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, float, Brutal.ImGuiApi.ImColor8, int, float)`
- `void AddCircleFilled(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, float, Brutal.ImGuiApi.ImColor8, int)`
- `void AddLine(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8, float)`
- `void AddNgon(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, float, Brutal.ImGuiApi.ImColor8, int, float)`
- `void AddNgonFilled(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, float, Brutal.ImGuiApi.ImColor8, int)`
- `void AddQuad(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8, float)`
- `void AddQuadFilled(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8)`
- `void AddRect(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8, float, Brutal.ImGuiApi.ImDrawFlags, float)`
- `void AddRectFilled(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8, float, Brutal.ImGuiApi.ImDrawFlags)`
- `void AddText(Brutal.ImGuiApi.ImDrawListPtr, Brutal.ImGuiApi.ImFontPtr, float, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8, Brutal.ImGuiApi.ImString, float, ref System.Nullable`1<Brutal.Numerics.float4>)`
- `void AddText(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8, Brutal.ImGuiApi.ImString)`
- `void AddTriangle(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8, float)`
- `void AddTriangleFilled(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImColor8)`
- `void PopClipRect(Brutal.ImGuiApi.ImDrawListPtr)`
- `void PushClipRect(Brutal.ImGuiApi.ImDrawListPtr, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2, bool)`

### Brutal.ImGuiApi.ImDrawListPtr

*referenced as a type only*

### Brutal.ImGuiApi.ImFontPtr

*referenced as a type only*

### Brutal.ImGuiApi.ImGui

- `Brutal.ImGuiApi.ImColor8 GetColorU32(Brutal.ImGuiApi.ImGuiCol, float)`
- `Brutal.ImGuiApi.ImDrawListPtr GetBackgroundDrawList(Brutal.ImGuiApi.ImGuiViewportPtr)`
- `Brutal.ImGuiApi.ImDrawListPtr GetForegroundDrawList(Brutal.ImGuiApi.ImGuiViewportPtr)`
- `Brutal.ImGuiApi.ImDrawListPtr GetWindowDrawList()`
- `Brutal.ImGuiApi.ImFontPtr GetFont()`
- `Brutal.ImGuiApi.ImGuiIOPtr GetIO()`
- `Brutal.ImGuiApi.ImGuiStylePtr GetStyle()`
- `Brutal.ImGuiApi.ImGuiViewportPtr FindViewportByID(Brutal.ImGuiApi.ImGuiID)`
- `Brutal.ImGuiApi.ImGuiViewportPtr GetMainViewport()`
- `Brutal.ImGuiApi.ImGuiViewportPtr GetWindowViewport()`
- `Brutal.Numerics.float2 CalcTextSize(Brutal.ImGuiApi.ImString, bool, float)`
- `Brutal.Numerics.float2 GetContentRegionAvail()`
- `Brutal.Numerics.float2 GetCursorScreenPos()`
- `Brutal.Numerics.float2 GetItemRectMax()`
- `Brutal.Numerics.float2 GetItemRectMin()`
- `Brutal.Numerics.float2 GetMousePos()`
- `bool Begin(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiWindowFlags)`
- `bool Begin(Brutal.ImGuiApi.ImString, ref bool, Brutal.ImGuiApi.ImGuiWindowFlags)`
- `bool BeginChild(Brutal.ImGuiApi.ImString, ref System.Nullable`1<Brutal.Numerics.float2>, Brutal.ImGuiApi.ImGuiChildFlags, Brutal.ImGuiApi.ImGuiWindowFlags)`
- `bool BeginCombo(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiComboFlags)`
- `bool BeginItemTooltip()`
- `bool BeginMainMenuBar()`
- `bool BeginMenu(Brutal.ImGuiApi.ImString, bool)`
- `bool BeginPopup(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiWindowFlags)`
- `bool BeginTabBar(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiTabBarFlags)`
- `bool BeginTabItem(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiTabItemFlags)`
- `bool BeginTable(Brutal.ImGuiApi.ImString, int, Brutal.ImGuiApi.ImGuiTableFlags, ref System.Nullable`1<Brutal.Numerics.float2>, float)`
- `bool Button(Brutal.ImGuiApi.ImString, ref System.Nullable`1<Brutal.Numerics.float2>)`
- `bool Checkbox(Brutal.ImGuiApi.ImString, ref bool)`
- `bool CollapsingHeader(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiTreeNodeFlags)`
- `bool InputDouble(Brutal.ImGuiApi.ImString, ref double, double, double, Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiInputTextFlags)`
- `bool InputInt(Brutal.ImGuiApi.ImString, ref int, int, int, Brutal.ImGuiApi.ImGuiInputTextFlags)`
- `bool InputText(Brutal.ImGuiApi.ImString, System.ReadOnlySpan`1<byte>, Brutal.ImGuiApi.ImGuiInputTextFlags, Brutal.ImGuiApi.ImGuiInputTextCallback, Brutal.Pointers.Ptr)`
- `bool InputTextMultiline(Brutal.ImGuiApi.ImString, System.ReadOnlySpan`1<byte>, ref System.Nullable`1<Brutal.Numerics.float2>, Brutal.ImGuiApi.ImGuiInputTextFlags, Brutal.ImGuiApi.ImGuiInputTextCallback, Brutal.Pointers.Ptr)`
- `bool InputTextWithHint(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImString, System.ReadOnlySpan`1<byte>, Brutal.ImGuiApi.ImGuiInputTextFlags, Brutal.ImGuiApi.ImGuiInputTextCallback, Brutal.Pointers.Ptr)`
- `bool IsItemActive()`
- `bool IsItemClicked(Brutal.ImGuiApi.ImGuiMouseButton)`
- `bool IsItemHovered(Brutal.ImGuiApi.ImGuiHoveredFlags)`
- `bool IsKeyDown(Brutal.ImGuiApi.ImGuiKey)`
- `bool IsKeyPressed(Brutal.ImGuiApi.ImGuiKey, bool)`
- `bool IsMouseClicked(Brutal.ImGuiApi.ImGuiMouseButton, bool)`
- `bool IsMouseDown(Brutal.ImGuiApi.ImGuiMouseButton)`
- `bool IsMouseReleased(Brutal.ImGuiApi.ImGuiMouseButton)`
- `bool IsWindowAppearing()`
- `bool IsWindowHovered(Brutal.ImGuiApi.ImGuiHoveredFlags)`
- `bool MenuItem(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImString, bool, bool)`
- `bool MenuItem(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImString, ref bool, bool)`
- `bool RadioButton(Brutal.ImGuiApi.ImString, bool)`
- `bool Selectable(Brutal.ImGuiApi.ImString, bool, Brutal.ImGuiApi.ImGuiSelectableFlags, ref System.Nullable`1<Brutal.Numerics.float2>)`
- `bool SliderFloat(Brutal.ImGuiApi.ImString, ref float, float, float, Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiSliderFlags)`
- `bool SliderInt(Brutal.ImGuiApi.ImString, ref int, int, int, Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiSliderFlags)`
- `bool SmallButton(Brutal.ImGuiApi.ImString)`
- `bool TableNextColumn()`
- `bool TableSetColumnIndex(int)`
- `bool TreeNode(Brutal.ImGuiApi.ImString)`
- `bool TreeNodeEx(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiTreeNodeFlags)`
- `float GetCursorPosX()`
- `float GetFontSize()`
- `float GetFrameHeight()`
- `float GetFrameHeightWithSpacing()`
- `float GetTextLineHeight()`
- `float GetTextLineHeightWithSpacing()`
- `uint ColorConvertFloat4ToU32(ref Brutal.Numerics.float4)`
- `void BeginDisabled(bool)`
- `void CloseCurrentPopup()`
- `void Dummy(ref Brutal.Numerics.float2)`
- `void End()`
- `void EndChild()`
- `void EndCombo()`
- `void EndDisabled()`
- `void EndMainMenuBar()`
- `void EndMenu()`
- `void EndPopup()`
- `void EndTabBar()`
- `void EndTabItem()`
- `void EndTable()`
- `void EndTooltip()`
- `void Image(Brutal.ImGuiApi.ImTextureRef, ref Brutal.Numerics.float2, ref System.Nullable`1<Brutal.Numerics.float2>, ref System.Nullable`1<Brutal.Numerics.float2>)`
- `void Indent(float)`
- `void OpenPopup(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiPopupFlags)`
- `void PopID()`
- `void PopItemFlag()`
- `void PopStyleColor(int)`
- `void PopStyleVar(int)`
- `void PopTextWrapPos()`
- `void ProgressBar(float, ref System.Nullable`1<Brutal.Numerics.float2>, Brutal.ImGuiApi.ImString)`
- `void PushID(Brutal.ImGuiApi.ImString)`
- `void PushID(int)`
- `void PushItemFlag(Brutal.ImGuiApi.ImGuiItemFlags, bool)`
- `void PushStyleColor(Brutal.ImGuiApi.ImGuiCol, ref Brutal.Numerics.float4)`
- `void PushStyleVar(Brutal.ImGuiApi.ImGuiStyleVar, ref Brutal.Numerics.float2)`
- `void PushTextWrapPos(float)`
- `void SameLine(float, float)`
- `void Separator()`
- `void SeparatorText(Brutal.ImGuiApi.ImString)`
- `void SetCursorPosX(float)`
- `void SetCursorScreenPos(ref Brutal.Numerics.float2)`
- `void SetItemDefaultFocus()`
- `void SetKeyboardFocusHere(int)`
- `void SetMouseCursor(Brutal.ImGuiApi.ImGuiMouseCursor)`
- `void SetNextFrameWantCaptureKeyboard(bool)`
- `void SetNextItemAllowOverlap()`
- `void SetNextItemWidth(float)`
- `void SetNextWindowBgAlpha(float)`
- `void SetNextWindowPos(ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImGuiCond, ref System.Nullable`1<Brutal.Numerics.float2>)`
- `void SetNextWindowSize(ref Brutal.Numerics.float2, Brutal.ImGuiApi.ImGuiCond)`
- `void SetTooltip(Brutal.ImGuiApi.ImString)`
- `void Spacing()`
- `void TableHeadersRow()`
- `void TableNextRow(Brutal.ImGuiApi.ImGuiTableRowFlags, float)`
- `void TableSetupColumn(Brutal.ImGuiApi.ImString, Brutal.ImGuiApi.ImGuiTableColumnFlags, float, Brutal.ImGuiApi.ImGuiID)`
- `void TableSetupScrollFreeze(int, int)`
- `void Text(Brutal.ImGuiApi.ImString)`
- `void TextColored(ref Brutal.Numerics.float4, Brutal.ImGuiApi.ImString)`
- `void TextDisabled(Brutal.ImGuiApi.ImString)`
- `void TextWrapped(Brutal.ImGuiApi.ImString)`
- `void TreePop()`
- `void Unindent(float)`

### Brutal.ImGuiApi.ImGuiChildFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiCol

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiComboFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiCond

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiHoveredFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiID

- `Brutal.ImGuiApi.ImGuiID op_Implicit(uint)`
- `uint op_Implicit(Brutal.ImGuiApi.ImGuiID)`

### Brutal.ImGuiApi.ImGuiIOPtr

- `ref Brutal.Numerics.float2 get_MousePos()`
- `ref bool get_KeyShift()`
- `ref bool get_WantCaptureKeyboard()`
- `ref bool get_WantCaptureMouse()`
- `ref bool get_WantTextInput()`
- `ref float get_MouseWheel()`

### Brutal.ImGuiApi.ImGuiInputTextCallback

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiInputTextFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiItemFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiKey

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiMouseButton

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiMouseCursor

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiPopupFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiSelectableFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiSliderFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiStylePtr

- `ref Brutal.Numerics.float2 get_FramePadding()`
- `ref Brutal.Numerics.float2 get_ItemSpacing()`
- `ref float get_ScrollbarSize()`

### Brutal.ImGuiApi.ImGuiStyleVar

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiTabBarFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiTabItemFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiTableColumnFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiTableFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiTableRowFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiTreeNodeFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImGuiViewportPtr

- `bool IsNull()`
- `ref Brutal.ImGuiApi.ImGuiID get_ID()`
- `ref Brutal.Numerics.float2 get_Pos()`
- `ref Brutal.Numerics.float2 get_Size()`

### Brutal.ImGuiApi.ImGuiWindowFlags

*referenced as a type only*

### Brutal.ImGuiApi.ImString

- `Brutal.ImGuiApi.ImString op_Implicit(string)`
- `void .ctor(int, int)`
- `void AppendFormatted(string, int, string)`
- `void AppendFormatted<1>(!!0, int, string)`
- `void AppendLiteral(System.ReadOnlySpan`1<char>)`

### Brutal.ImGuiApi.ImTextureRef

*referenced as a type only*

## Brutal.Ktx

### Brutal.KtxApi.Abstractions.KtxTextureExtensions

- `Brutal.KtxApi.KtxErrorCode GetImageData(Brutal.KtxApi.KtxTexture2Handle, uint, uint, uint, ref System.Span`1<byte>)`

### Brutal.KtxApi.KtxErrorCode

*referenced as a type only*

### Brutal.KtxApi.KtxTexture2

- `Brutal.KtxApi.KtxErrorCode CreateFromNamedFile(System.ReadOnlySpan`1<byte>, Brutal.KtxApi.KtxTextureCreateFlagBits, ref Brutal.KtxApi.KtxTexture2Handle)`
- `Brutal.KtxApi.VkFormat GetVkFormat(Brutal.KtxApi.KtxTexture2Handle)`
- `void Destroy(Brutal.KtxApi.KtxTexture2Handle)`

### Brutal.KtxApi.KtxTexture2Handle

- `uint get_BaseWidth()`
- `uint get_NumFaces()`
- `uint get_NumLevels()`

### Brutal.KtxApi.KtxTextureCreateFlagBits

*referenced as a type only*

### Brutal.KtxApi.VkFormat

*referenced as a type only*

## Brutal.Numerics

### Brutal.Numerics.Color

- `Preset White`
- `Preset Yellow`

### Brutal.Numerics.Color+Preset

- `Brutal.Numerics.byte4 op_Implicit(ref Preset)`

### Brutal.Numerics.Pack

*referenced as a type only*

### Brutal.Numerics.Pack+Float

*referenced as a type only*

### Brutal.Numerics.Unpack

*referenced as a type only*

### Brutal.Numerics.Unpack+Float

*referenced as a type only*

### Brutal.Numerics.byte4

- `void .ctor(byte, byte, byte, byte)`

### Brutal.Numerics.double2

- `double X`
- `double Y`

### Brutal.Numerics.double3

- `Brutal.Numerics.double3 Cross(Brutal.Numerics.double3, Brutal.Numerics.double3)`
- `Brutal.Numerics.double3 Unpack(ref Brutal.Numerics.float3, Float)`
- `Brutal.Numerics.double3 get_One()`
- `Brutal.Numerics.double3 get_UnitX()`
- `Brutal.Numerics.double3 get_UnitY()`
- `Brutal.Numerics.double3 get_UnitZ()`
- `Brutal.Numerics.double3 get_Zero()`
- `Brutal.Numerics.double3 op_Addition(Brutal.Numerics.double3, Brutal.Numerics.double3)`
- `Brutal.Numerics.double3 op_Division(Brutal.Numerics.double3, double)`
- `Brutal.Numerics.double3 op_Multiply(Brutal.Numerics.double3, double)`
- `Brutal.Numerics.double3 op_Subtraction(Brutal.Numerics.double3, Brutal.Numerics.double3)`
- `Brutal.Numerics.double3 op_UnaryNegation(Brutal.Numerics.double3)`
- `bool Equals(Brutal.Numerics.double3)`
- `double Dot(Brutal.Numerics.double3, Brutal.Numerics.double3)`
- `double Length()`
- `double LengthSquared()`
- `double X`
- `double Y`
- `double Z`
- `void .ctor(double, double, double)`

### Brutal.Numerics.double4

- `double W`
- `double X`
- `double Y`
- `double Z`
- `void .ctor(double, double, double, double)`

### Brutal.Numerics.double4x4

- `Brutal.Numerics.double4x4 CreateFromQuaternion(Brutal.Numerics.doubleQuat)`
- `Brutal.Numerics.double4x4 CreateScale(Brutal.Numerics.double3)`
- `Brutal.Numerics.double4x4 CreateTranslation(Brutal.Numerics.double3)`
- `Brutal.Numerics.double4x4 Unpack(ref Brutal.Numerics.float4x4)`
- `Brutal.Numerics.double4x4 get_Identity()`
- `Brutal.Numerics.double4x4 op_Multiply(Brutal.Numerics.double4x4, Brutal.Numerics.double4x4)`
- `bool Invert(Brutal.Numerics.double4x4, ref Brutal.Numerics.double4x4)`
- `double get_M11()`
- `double get_M12()`
- `double get_M13()`
- `double get_M14()`
- `double get_M21()`
- `double get_M22()`
- `double get_M23()`
- `double get_M24()`
- `double get_M31()`
- `double get_M32()`
- `double get_M33()`
- `double get_M34()`
- `double get_M41()`
- `double get_M42()`
- `double get_M43()`
- `double get_M44()`
- `void .ctor(double, double, double, double, double, double, double, double, double, double, double, double, double, double, double, double)`
- `void set_M11(double)`
- `void set_M12(double)`
- `void set_M13(double)`
- `void set_M14(double)`
- `void set_M21(double)`
- `void set_M22(double)`
- `void set_M23(double)`
- `void set_M24(double)`
- `void set_M31(double)`
- `void set_M32(double)`
- `void set_M33(double)`
- `void set_M34(double)`
- `void set_M41(double)`
- `void set_M42(double)`
- `void set_M43(double)`
- `void set_M44(double)`

### Brutal.Numerics.doubleQuat

- `Brutal.Numerics.double3 op_Multiply(Brutal.Numerics.doubleQuat, Brutal.Numerics.double3)`
- `Brutal.Numerics.doubleQuat Concatenate(Brutal.Numerics.doubleQuat, Brutal.Numerics.doubleQuat)`
- `Brutal.Numerics.doubleQuat Conjugate(Brutal.Numerics.doubleQuat)`
- `Brutal.Numerics.doubleQuat CreateFromAxisAngle(Brutal.Numerics.double3, double)`
- `Brutal.Numerics.doubleQuat CreateFromRotationMatrix(Brutal.Numerics.double4x4)`
- `Brutal.Numerics.doubleQuat CreateFromYawPitchRoll(double, double, double)`
- `Brutal.Numerics.doubleQuat Normalize(Brutal.Numerics.doubleQuat)`
- `Brutal.Numerics.doubleQuat Slerp(Brutal.Numerics.doubleQuat, Brutal.Numerics.doubleQuat, double)`
- `Brutal.Numerics.doubleQuat get_Identity()`
- `Brutal.Numerics.doubleQuat op_Multiply(Brutal.Numerics.doubleQuat, Brutal.Numerics.doubleQuat)`
- `double W`
- `double X`
- `double Y`
- `double Z`
- `void .ctor(double, double, double, double)`

### Brutal.Numerics.float2

- `Brutal.Numerics.float2 Clamp(Brutal.Numerics.float2, Brutal.Numerics.float2, Brutal.Numerics.float2)`
- `Brutal.Numerics.float2 get_One()`
- `Brutal.Numerics.float2 get_Zero()`
- `Brutal.Numerics.float2 op_Addition(Brutal.Numerics.float2, Brutal.Numerics.float2)`
- `Brutal.Numerics.float2 op_Division(Brutal.Numerics.float2, Brutal.Numerics.float2)`
- `Brutal.Numerics.float2 op_Division(Brutal.Numerics.float2, float)`
- `Brutal.Numerics.float2 op_Multiply(Brutal.Numerics.float2, float)`
- `Brutal.Numerics.float2 op_Subtraction(Brutal.Numerics.float2, Brutal.Numerics.float2)`
- `Brutal.Numerics.float2 op_UnaryNegation(Brutal.Numerics.float2)`
- `float Distance(Brutal.Numerics.float2, Brutal.Numerics.float2)`
- `float Length()`
- `float X`
- `float Y`
- `void .ctor(float, float)`

### Brutal.Numerics.float3

- `Brutal.Numerics.float3 Pack(ref Brutal.Numerics.double3, Float)`
- `Brutal.Numerics.float3 get_Zero()`
- `Brutal.Numerics.float3 op_Multiply(Brutal.Numerics.float3, float)`
- `float X`
- `float Y`
- `float Z`
- `void .ctor(float, float, float)`

### Brutal.Numerics.float4

- `Brutal.Numerics.float4 op_Addition(Brutal.Numerics.float4, Brutal.Numerics.float4)`
- `Brutal.Numerics.float4 op_Multiply(Brutal.Numerics.float4, float)`
- `float W`
- `float X`
- `float Y`
- `float Z`
- `void .ctor(Brutal.Numerics.float3, float)`
- `void .ctor(float, float, float, float)`

### Brutal.Numerics.float4x4

- `Brutal.Numerics.float4 W`
- `Brutal.Numerics.float4 X`
- `Brutal.Numerics.float4 Y`
- `Brutal.Numerics.float4 Z`
- `Brutal.Numerics.float4x4 Pack(ref Brutal.Numerics.double4x4)`
- `Brutal.Numerics.float4x4 get_Identity()`

### Brutal.Numerics.floatQuat

*referenced as a type only*

### Brutal.Numerics.int2

- `Brutal.Numerics.int2 get_Zero()`
- `int X`
- `int Y`
- `void .ctor(int, int)`

## Brutal.ShaderC

### Brutal.ShaderCApi.CompileOptions

*referenced as a type only*

## Brutal.Vulkan

### Brutal.VulkanApi.CommandBuffer

*referenced as a type only*

### Brutal.VulkanApi.Device

*referenced as a type only*

### Brutal.VulkanApi.PhysicalDevice

*referenced as a type only*

### Brutal.VulkanApi.Queue

*referenced as a type only*

### Brutal.VulkanApi.VkAccessFlags2

*referenced as a type only*

### Brutal.VulkanApi.VkBuffer

*referenced as a type only*

### Brutal.VulkanApi.VkBufferMemoryBarrier2

*referenced as a type only*

### Brutal.VulkanApi.VkBufferUsageFlags

*referenced as a type only*

### Brutal.VulkanApi.VkCommandBufferLevel

*referenced as a type only*

### Brutal.VulkanApi.VkCommandBufferUsageFlags

*referenced as a type only*

### Brutal.VulkanApi.VkDescriptorSet

*referenced as a type only*

### Brutal.VulkanApi.VkDescriptorSetLayout

*referenced as a type only*

### Brutal.VulkanApi.VkDeviceExtensions

- `void Dispatch<1>(!!0, int, int, int)`
- `void End<1>(!!0)`

### Brutal.VulkanApi.VkExtent2D

- `int Height`
- `int Width`
- `void .ctor(int, int)`

### Brutal.VulkanApi.VkFormat

*referenced as a type only*

### Brutal.VulkanApi.VkImageCreateFlags

*referenced as a type only*

### Brutal.VulkanApi.VkImageMemoryBarrier2

*referenced as a type only*

### Brutal.VulkanApi.VkImageSubresourceRange

*referenced as a type only*

### Brutal.VulkanApi.VkImageUsageFlags

*referenced as a type only*

### Brutal.VulkanApi.VkImageView

*referenced as a type only*

### Brutal.VulkanApi.VkInstance

*referenced as a type only*

### Brutal.VulkanApi.VkInstance+FunctionTable

*referenced as a type only*

### Brutal.VulkanApi.VkInstanceExtensions

- `Brutal.VulkanApi.VkPhysicalDeviceFeatures GetFeatures(Brutal.VulkanApi.VulkanHandleWrapper`2<Brutal.VulkanApi.VkPhysicalDevice, FunctionTable>)`

### Brutal.VulkanApi.VkMemoryBarrier2

- `Brutal.VulkanApi.VkAccessFlags2 DstAccessMask`
- `Brutal.VulkanApi.VkAccessFlags2 SrcAccessMask`
- `Brutal.VulkanApi.VkPipelineStageFlags2 DstStageMask`
- `Brutal.VulkanApi.VkPipelineStageFlags2 SrcStageMask`
- `void .ctor()`

### Brutal.VulkanApi.VkMemoryPropertyFlags

*referenced as a type only*

### Brutal.VulkanApi.VkPhysicalDevice

*referenced as a type only*

### Brutal.VulkanApi.VkPhysicalDeviceFeatures

- `Brutal.Bool32 ShaderStorageImageMultisample`

### Brutal.VulkanApi.VkPipelineStageFlags2

*referenced as a type only*

### Brutal.VulkanApi.VkPushConstantRange

- `Brutal.ByteSize32 Offset`
- `Brutal.ByteSize32 Size`
- `Brutal.VulkanApi.VkShaderStageFlags StageFlags`
- `void .ctor()`

### Brutal.VulkanApi.VkSampleCountFlags

*referenced as a type only*

### Brutal.VulkanApi.VkSampler

*referenced as a type only*

### Brutal.VulkanApi.VkShaderModule

- `nint get_VkHandle()`

### Brutal.VulkanApi.VkShaderStageFlags

*referenced as a type only*

### Brutal.VulkanApi.VkSpecializationInfo

*referenced as a type only*

### Brutal.VulkanApi.VkSpecializationMapEntry

- `Brutal.ByteSize32 Offset`
- `Brutal.ByteSize64 Size`
- `int ConstantID`
- `void .ctor()`

### Brutal.VulkanApi.VulkanHandleWrapper`2

*referenced as a type only*

## Brutal.Vulkan.Abstractions

### Brutal.VulkanApi.Abstractions.BufferEx

- `Brutal.VulkanApi.VkBuffer get_VkBuffer()`

### Brutal.VulkanApi.Abstractions.BufferEx+CreateInfo

- `Brutal.ByteSize BufferSize`
- `Brutal.VulkanApi.VkBufferUsageFlags BufferUsage`
- `Brutal.VulkanApi.VkMemoryPropertyFlags AllocRequiredProperties`
- `string Name`

### Brutal.VulkanApi.Abstractions.BufferExExtensions

- `Brutal.VulkanApi.Abstractions.BufferEx CreateBuffer(Brutal.VulkanApi.Abstractions.IBufferAllocator, CreateInfo)`

### Brutal.VulkanApi.Abstractions.CommandBufferExtensions

- `void Begin(Brutal.VulkanApi.CommandBuffer, Brutal.VulkanApi.VkCommandBufferUsageFlags)`

### Brutal.VulkanApi.Abstractions.DescriptorSetLayoutEx

- `Brutal.VulkanApi.VkDescriptorSetLayout op_Implicit(Brutal.VulkanApi.Abstractions.DescriptorSetLayoutEx)`

### Brutal.VulkanApi.Abstractions.DeviceEx

*referenced as a type only*

### Brutal.VulkanApi.Abstractions.IBufferAllocator

*referenced as a type only*

### Brutal.VulkanApi.Abstractions.IImageAllocator

*referenced as a type only*

### Brutal.VulkanApi.Abstractions.MappableExtensions

- `Brutal.VulkanApi.Abstractions.MappedMemory Map<1>(!!0)`

### Brutal.VulkanApi.Abstractions.MappedMemory

- `System.Span`1<!!0> AsSpan<1>()`

### Brutal.VulkanApi.Abstractions.StagingPool

- `Brutal.VulkanApi.CommandBuffer NextCommandBuffer()`

### Brutal.VulkanApi.Abstractions.StagingPoolExtensions

- `Brutal.VulkanApi.Abstractions.StagingPool CreateStagingPool(Brutal.VulkanApi.Abstractions.IBufferAllocator, Brutal.VulkanApi.Queue, int, Brutal.VulkanApi.VkCommandBufferLevel)`

## KSA

### KSA.ActiveChute

*referenced as a type only*

### KSA.ActiveEnginePerformance

- `float MassFlowRate`
- `float MinThrottle`
- `float Thrust`
- `float get_ExhaustVelocity()`

### KSA.ActiveNozzle

*referenced as a type only*

### KSA.Aero.AeroMesh

- `KSA.Aero.AeroSurface Surface`

### KSA.Aero.AeroMeshSource

*referenced as a type only*

### KSA.Aero.AeroShapeSetBuilder

- `bool TryAdd(KSA.ColliderTemplate, float, System.Numerics.Quaternion, System.Numerics.Vector3, int)`

### KSA.Aero.AeroSurface

*referenced as a type only*

### KSA.Aero.AeroSurfaceFlow

- `bool Update(System.Numerics.Vector3)`
- `void .ctor(KSA.Aero.AeroSurface, BepuUtilities.Memory.BufferPool)`

### KSA.Aero.Aerodynamics

- `KSA.Aero.AeroMesh get_Mesh()`
- `KSA.Aero.AeroMeshSource get_Source()`

### KSA.Aero.LocalInclinationLaw

- `KSA.Aero.SurfaceLoads ComputeLoads(KSA.Aero.AeroSurfaceFlow, ref KSA.Aero.SkinFrictionLaw, System.Numerics.Vector3, System.Numerics.Vector3, System.Numerics.Vector3)`
- `void .ctor(float, float)`

### KSA.Aero.SkinFrictionLaw

- `void .ctor(KSA.AtmosphericMixture, double, double, double, System.Nullable`1<double>)`

### KSA.Aero.SurfaceLoads

- `System.Numerics.Vector3 get_ForcePerDynamicPressure()`
- `System.Numerics.Vector3 get_MomentPerDynamicPressure()`

### KSA.AsmbTankTemplate

- `float GetWallYieldStrength()`

### KSA.AsmbTransformTemplate

- `Brutal.Numerics.floatQuat GetPaf2Asmb()`
- `KSA.Vector3Reference LocationAsmb`

### KSA.Astronomical

- `Brutal.Numerics.double3 GetPositionEcl()`
- `Brutal.Numerics.double3 GetVelocityEcl()`
- `Brutal.Numerics.doubleQuat GetBodyFixed2Ecl()`
- `KSA.KeyHash get_Hash()`
- `KSA.OrbitView OrbitView`
- `double get_MeanRadius()`
- `string get_Id()`
- `void UpdatePerFrameData()`

### KSA.AstronomicalTemplate

- `KSA.AuroraReference GetAurora()`
- `KSA.MagnetosphereReference MagnetosphereReference`

### KSA.Atmosphere.Rendering.CloudRenderer

- `KSA.Rendering.RenderImage GetLowResolutionCloudColorTarget()`
- `KSA.Rendering.RenderImage GetLowResolutionCloudDistanceTarget()`
- `KSA.Rendering.RenderImage GetUpscaledCloudColorFlipTarget()`
- `KSA.Rendering.RenderImage GetUpscaledCloudColorFlopTarget()`
- `KSA.Rendering.RenderImage GetUpscaledDistanceFlipTarget()`
- `KSA.Rendering.RenderImage GetUpscaledDistanceFlopTarget()`
- `bool IsUpscaledHistoryInFlip()`

### KSA.Atmosphere.Rendering.CloudShadowRenderData

- `Brutal.ByteSize DynamicUboStride`

### KSA.AtmosphereReference

- `KSA.PhysicalAtmosphereReference Physical`

### KSA.AtmosphereRenderer

- `Brutal.VulkanApi.Abstractions.DescriptorSetLayoutEx GetAtmosphereLutsDescriptorSetLayout()`
- `Brutal.VulkanApi.VkDescriptorSet GetAtmosphereLutsDescriptorSet(int)`

### KSA.AtmosphereTemperaturePoint

- `double K`

### KSA.AtmosphericBody

- `bool RenderClouds`

### KSA.AtmosphericMixture

- `double ComputeGamma(double)`
- `double ComputeSpeedOfSound(double)`
- `double get_SpecificGasConstant()`

### KSA.AttitudeControlSystem

*referenced as a type only*

### KSA.AuroraReference

- `KSA.ColorRgbReference Green`
- `KSA.ColorRgbReference Red`
- `void .ctor()`

### KSA.BeltDoseRate

- `KSA.BeltDoseRate op_Addition(KSA.BeltDoseRate, KSA.BeltDoseRate)`

### KSA.BindingValue

- `KSA.BindingValueKind get_Kind()`
- `KSA.KeyBindingValue get_Key()`

### KSA.BindingValueKind

*referenced as a type only*

### KSA.BoundingBoxCdA

- `Brutal.Numerics.float3 Negative`
- `Brutal.Numerics.float3 Positive`

### KSA.BoxColliderTemplate

- `KSA.DistanceReference LengthX`
- `KSA.DistanceReference LengthY`
- `KSA.DistanceReference LengthZ`

### KSA.BubbleFrame

*referenced as a type only*

### KSA.BubbleFrameEx

- `bool IsCcf(KSA.BubbleFrame)`
- `bool IsCci(KSA.BubbleFrame)`

### KSA.BubbleOrigin

- `Brutal.Numerics.double3 PositionBub`
- `Brutal.Numerics.double3 VelocityBub`
- `KSA.BubbleFrame BubFrame`
- `KSA.IParentBody Parent`
- `KSA.UniverseTime Time`

### KSA.Camera

- `Brutal.Numerics.double3 EclToEgo(Brutal.Numerics.double3)`
- `Brutal.Numerics.double3 EgoToEcl(Brutal.Numerics.double3)`
- `Brutal.Numerics.double3 GetForwardEcl()`
- `Brutal.Numerics.double3 GetPositionEgo(KSA.IPosition)`
- `Brutal.Numerics.double3 GetRightEcl()`
- `Brutal.Numerics.double3 GetUpEcl()`
- `Brutal.Numerics.double3 GetVelocityEgo(KSA.IVelocity)`
- `Brutal.Numerics.double4 EgoToClipDouble(Brutal.Numerics.double3)`
- `Brutal.Numerics.doubleQuat LookAtRotation(Brutal.Numerics.double3, Brutal.Numerics.double3)`
- `Brutal.Numerics.float2 EclToScreen(Brutal.Numerics.double3, bool)`
- `Brutal.Numerics.float2 EgoToScreen(Brutal.Numerics.double3, bool)`
- `Brutal.Numerics.float2 ScreenSize`
- `Brutal.Numerics.int2 FramebufferSize`
- `KSA.Celestial get_NearbyCelestial()`
- `KSA.IFollowable get_Following()`
- `KSA.Ray ScreenToEgoRay(Brutal.Numerics.float2)`
- `KSA.ViewProjection get_MVP()`
- `KSA.ViewProjection get_VPInv()`
- `double ComputeAtmosphericPressure()`
- `double CurrentAltitudeKm`
- `double DistanceTo(Brutal.Numerics.double3)`
- `double DistanceToNearbyCelestialKm`
- `double DistanceToNearbyCelestialSurfaceMeanKm`
- `double GetObjectDiameterPixels(double, double)`
- `double NearbyCelestialTerrainHeight`
- `float GetFieldOfView()`
- `void LookAt(Brutal.Numerics.double3, Brutal.Numerics.double3, Brutal.Numerics.double3)`
- `void OnFrame(double)`
- `void SetFieldOfView(float)`
- `void SetFollow(KSA.IFollowable, bool, bool, bool)`
- `void Unfollow(bool)`
- `void set_NearbyCelestial(KSA.Celestial)`

### KSA.CameraMode

*referenced as a type only*

### KSA.CameraReferenceFrame

*referenced as a type only*

### KSA.Celestial

- `Brutal.Numerics.double3 GetDirCcfFromLatLon(double, double)`
- `Brutal.Numerics.double3 GetRotationAxisCce()`
- `Brutal.Numerics.double3 GetSurfacePositionEclFromCce(Brutal.Numerics.double3, bool)`
- `Brutal.Numerics.doubleQuat GetCce2Ccf()`
- `Brutal.Numerics.doubleQuat GetCce2Cci()`
- `Brutal.Numerics.doubleQuat GetCcf2Cce()`
- `Brutal.Numerics.doubleQuat GetCcf2Cci()`
- `Brutal.Numerics.doubleQuat GetCcf2Cci(KSA.UniverseTime)`
- `Brutal.Numerics.doubleQuat GetCci2Cce()`
- `Brutal.Numerics.doubleQuat GetCci2Ccf()`
- `KSA.AtmosphereReference GetAtmosphereReference()`
- `KSA.CelestialTemplate get_BodyTemplate()`
- `KSA.CelestialTerrain get_Terrain()`
- `KSA.IParentBody get_Parent()`
- `KSA.PhysicalAtmosphere GetPhysicalAtmosphere()`
- `KSA.Rendering.Water.Data.OceanReference GetOceanReference()`
- `bool IsBillboarded()`
- `double GetAngularVelocity()`
- `double GetLatitudeFromCce(Brutal.Numerics.double3)`
- `double GetLongitudeFromCce(Brutal.Numerics.double3)`
- `double GetTerrainHeight(KSA.Camera, bool)`
- `double GetTerrainHeightFromDirCce(Brutal.Numerics.double3, bool)`
- `double GetTerrainHeightFromDirCcf(Brutal.Numerics.double3, bool)`
- `double get_Mass()`
- `double get_MaxTerrainRadius()`
- `void AddEmitter(Handle<KSA.Rendering.Particles.ParticleUpdateData, KSA.Rendering.Particles.ParticleRenderData>)`
- `void RemoveEmitter(Handle<KSA.Rendering.Particles.ParticleUpdateData, KSA.Rendering.Particles.ParticleRenderData>)`

### KSA.CelestialSystem

- `KSA.Astronomical Get(string)`
- `KSA.Astronomical GetIndex(int)`
- `KSA.LookupCollection`1<KSA.Astronomical> get_All()`
- `int get_Count()`

### KSA.CelestialTemplate

- `KSA.CloudsReference CloudsReference`
- `KSA.DataReference`1<KSA.TextureReference> DiffuseReference`
- `System.Collections.Generic.List`1<KSA.LocationReference> Locations`

### KSA.CelestialTerrain

- `double get_MaxTerrainHeightApprox()`

### KSA.ChamberCore`1

*referenced as a type only*

### KSA.ChannelWrapper

- `KSA.SpatialAudio get_SpatialAudio()`
- `float get_FadeVolumeMultiplier()`
- `float get_HpfValue()`
- `float get_LpfValue()`
- `float get_PitchMultiplier()`
- `float get_SimPitchMultiplier()`
- `float get_SoundVolumeMultiplier()`
- `float get_VolumeMultiplier()`

### KSA.CloudLayerReference

- `KSA.DistanceReference get_BottomAltitude()`
- `KSA.DistanceReference get_TopAltitude()`
- `KSA.Vector3Reference RotationSpeed`
- `KSA.VolumetricCloudReference VolumetricCloud`

### KSA.CloudsReference

- `System.Collections.Generic.List`1<KSA.CloudLayerReference> Layers`

### KSA.ColliderModule

- `Brutal.Numerics.double3 PositionPartAsmb`
- `bool NeedsColliderUpdate`
- `double get_Scale()`
- `void SetScale(ref KSA.ScaleFactors)`

### KSA.ColliderModule+Template

- `System.Collections.Generic.List`1<KSA.ColliderTemplate> Colliders`

### KSA.ColliderTemplate

- `Brutal.Numerics.double3 get_ShapeOffsetCollider()`
- `KSA.Vector3Reference Collider2Asmb`
- `KSA.Vector3Reference LocationAsmb`

### KSA.ColorRgbReference

- `float B`
- `float G`
- `float R`

### KSA.Combustor

*referenced as a type only*

### KSA.CombustorConfig

- `KSA.FixedReactionTable Lut`
- `float CombustionPressureMax`

### KSA.CommsSignal

- `KSA.SignalStatus get_Status()`

### KSA.ConicalTankTemplate

- `KSA.DistanceReference Length`
- `KSA.DistanceReference RadiusBase`
- `KSA.DistanceReference RadiusTop`
- `KSA.DistanceReference WallThickness`
- `double DomeHeightFraction`

### KSA.Constants

- `string get_DocumentsFolderPath()`

### KSA.ConstraintSim

- `KSA.ShapesUnlock UnlockShapesBlocking()`

### KSA.Control

*referenced as a type only*

### KSA.ControlAuthority

*referenced as a type only*

### KSA.Controller

- `Brutal.GlfwApi.GlfwCursorMode GetCursorMode()`
- `KSA.Camera Camera`
- `bool IsMouseDrag()`
- `bool OnCursorPos(Brutal.GlfwApi.GlfwWindow, Brutal.Numerics.double2)`
- `bool OnMouseButton(Brutal.GlfwApi.GlfwWindow, Brutal.GlfwApi.GlfwMouseButton, Brutal.GlfwApi.GlfwButtonAction, Brutal.GlfwApi.GlfwModifier)`
- `bool OnScroll(Brutal.GlfwApi.GlfwWindow, Brutal.Numerics.double2)`

### KSA.CopyOnWriteList`1

*referenced as a type only*

### KSA.CrewDisposition

*referenced as a type only*

### KSA.CrewSeatResult

*referenced as a type only*

### KSA.CylinderColliderTemplate

- `KSA.DistanceReference LengthY`
- `KSA.DistanceReference Radius`

### KSA.CylindricalTankTemplate

- `KSA.DistanceReference Length`
- `KSA.DistanceReference OuterRadius`
- `KSA.DistanceReference WallThickness`
- `double DomeHeightFraction`

### KSA.DataReference

- `string Ref`

### KSA.DataReference`1

*referenced as a type only*

### KSA.Decoupler

- `Connector Connector`
- `bool get_IsEnabled()`
- `void SetIsActive(KSA.Vehicle, bool)`

### KSA.DefaultVehicleSaves

- `KSA.VehicleSave FindSave(string)`

### KSA.Deformation.Dent

- `Brutal.Numerics.float3 Center`
- `Brutal.Numerics.float3 Direction`
- `float Depth`
- `float Radius`

### KSA.DensityReference

- `double op_Implicit(KSA.DensityReference)`

### KSA.DerivedData

*referenced as a type only*

### KSA.DistanceReference

- `double InMeters()`
- `double op_Implicit(KSA.DistanceReference)`

### KSA.Disturbances

- `Brutal.Numerics.double3 get_ForceBody()`
- `Brutal.Numerics.double3 get_TorqueBody()`
- `void AddForceBody(Brutal.Numerics.double3, Brutal.Numerics.double3)`

### KSA.DoseRates

- `KSA.SievertsPerSecond get_Cosmic()`
- `void set_Cosmic(KSA.SievertsPerSecond)`

### KSA.Double3Ex

- `Brutal.Numerics.double3 FromBepu(System.Numerics.Vector3)`
- `Brutal.Numerics.double3 Transform(Brutal.Numerics.double3, Brutal.Numerics.double4x4)`
- `Brutal.Numerics.double3 Transform(Brutal.Numerics.double3, Brutal.Numerics.doubleQuat)`
- `System.Numerics.Vector3 ToBepu(Brutal.Numerics.double3)`

### KSA.DoubleReference

- `double Value`

### KSA.EditorTag

- `KSA.EditorTag Hidden`

### KSA.EmptyStruct

*referenced as a type only*

### KSA.EngineController

- `KSA.RocketControllerData SeaLevelData`
- `KSA.RocketControllerData VacuumData`
- `KSA.Rocket[] Rockets`
- `bool get_IsActive()`
- `float MinimumThrottle`
- `int get_Sequence()`
- `void SetIsActive(KSA.Vehicle, bool)`

### KSA.EngineControllerGlobalState

*referenced as a type only*

### KSA.EngineControllerState

- `bool IsPropellantAvailable`
- `double CommandBurnTime`
- `float CommandThrottle`

### KSA.EngineFlags

*referenced as a type only*

### KSA.ExplosionContext

- `KSA.BubbleOrigin Anchor`
- `float AmbientPressurePa`
- `float IntensityJ`

### KSA.ExplosionFlashSystem

*referenced as a type only*

### KSA.ExplosionSystem

- `void SpawnPreset(string, ref KSA.ExplosionContext)`

### KSA.ExplosionVolumeManager

*referenced as a type only*

### KSA.ExplosionVolumeSpawner

*referenced as a type only*

### KSA.ExplosionVolumeStore

*referenced as a type only*

### KSA.FileReference

- `string get_ModPath()`

### KSA.FixedController

- `Brutal.Numerics.double3 CameraOffset`
- `Brutal.Numerics.double3 CameraRotation`
- `void .ctor(KSA.Camera, string)`
- `void OnFrame(KSA.IViewport, double)`

### KSA.FixedReaction

- `KSA.FixedReactionTable Lut`

### KSA.FixedReactionTable

*referenced as a type only*

### KSA.FlightComputer

- `Brutal.Numerics.double3 CustomAttitudeTarget`
- `Brutal.Numerics.float3 AngleTurnaround`
- `Brutal.Numerics.float3 ErrorAngles`
- `Brutal.Numerics.float3 ErrorRates`
- `Brutal.Numerics.float3 RateBit`
- `Brutal.Numerics.float3 RcsTorqueAuthority`
- `KSA.ActiveEnginePerformance ActiveEnginePerformanceMax`
- `KSA.FlightComputerAttitudeMode AttitudeMode`
- `KSA.FlightComputerAttitudeTrackTarget AttitudeTrackTarget`
- `KSA.FlightComputerBurnMode BurnMode`
- `KSA.FlightComputerRollMode RollMode`
- `KSA.PerAxisAttitudeControlSystem ActiveControlSystem`
- `KSA.VehicleReferenceFrame AttitudeFrame`
- `VehicleConfigInfo get_VehicleConfig()`
- `float AngleDeadband`
- `float ManualGLoadThrottleCap`
- `float RateLimit`
- `void ReadUpdatedVehicleConfiguration(KSA.Vehicle)`
- `void SetAttitudeProfile(KSA.FlightComputerAttitudeProfile)`
- `void SetManualThrustMode(KSA.FlightComputerManualThrustMode)`

### KSA.FlightComputer+VehicleConfigInfo

- `System.Collections.Generic.List`1<KSA.GimbalController> Gimbals`
- `System.Collections.Generic.List`1<KSA.ThrusterController> Thrusters`

### KSA.FlightComputerAttitudeMode

*referenced as a type only*

### KSA.FlightComputerAttitudeProfile

*referenced as a type only*

### KSA.FlightComputerAttitudeTrackTarget

*referenced as a type only*

### KSA.FlightComputerBurnMode

*referenced as a type only*

### KSA.FlightComputerManualThrustMode

*referenced as a type only*

### KSA.FlightComputerOutput

- `bool AnyActuatorCommanded`

### KSA.FlightComputerRollMode

*referenced as a type only*

### KSA.FlightPlan

- `KSA.UniverseTime get_ExpiryGameTime()`
- `void .ctor(KSA.Orbit, KSA.KeyHash)`

### KSA.Float3Ex

- `Brutal.Numerics.float3 Transform(Brutal.Numerics.float3, Brutal.Numerics.floatQuat)`

### KSA.FxDeformation

- `void ClearDents()`
- `void ReportContact(KSA.Part, Brutal.Numerics.float3, Brutal.Numerics.float3, Brutal.Numerics.float3, double, double)`

### KSA.FxDeformation+Shared

- `int TotalReported`

### KSA.FxDeformation+VehicleDents

- `System.ReadOnlySpan`1<KSA.Deformation.Dent> get_Dents()`
- `void EnsureBuilt(KSA.PartTree, ulong)`

### KSA.GameAudio

- `KSA.Camera GetAudioCamera()`
- `bool IsStillActive(KSA.IChannel)`

### KSA.GameSave

- `string get_Id()`
- `void Load()`

### KSA.GameSaves

- `KSA.GameSave get_Selected()`
- `string get_SaveFolderPath()`
- `void LoadSaveGame(string)`
- `void MakeUncompressedSave(string)`

### KSA.GameSettings

- `GraphicsSettings Graphics`
- `KSA.GameSettings get_Current()`
- `bool ShowClouds()`

### KSA.GameSettings+GraphicsSettings

- `bool Particles`

### KSA.Gas

- `float StorageTemperature`
- `float get_SpecificGasConstant()`

### KSA.GenericImGuiViewport

- `Brutal.Numerics.float2 GetPan()`
- `float GetZoom()`
- `void .ctor()`
- `void CreateDraggableZoomableViewport(Brutal.Numerics.float2, ref Brutal.Numerics.float2, ref Brutal.Numerics.float2)`
- `void ResetView()`

### KSA.Gimbal

- `KSA.GimbalAxis AxisY`
- `KSA.GimbalAxis AxisZ`

### KSA.GimbalAxis

- `float MaxAngle`

### KSA.GimbalController

- `void RecomputeStaticData()`

### KSA.GizmosRenderer

- `void DrawLine(Brutal.Numerics.double3, Brutal.Numerics.double3, Brutal.Numerics.float4)`
- `void DrawSphere(Brutal.Numerics.double3, float, Brutal.Numerics.float4)`

### KSA.GpuTextureSystem

- `Brutal.VulkanApi.VkDescriptorSet get_DescriptorSet()`
- `Brutal.VulkanApi.VkDescriptorSetLayout get_Layout()`
- `int SamplerClampHandle`

### KSA.GroundTrackWindow

- `Brutal.Numerics.float2 ProjectOnImage(Brutal.Numerics.float2, Brutal.Numerics.float2, double, double, Brutal.Numerics.float2, Brutal.Numerics.float2)`
- `KSA.GenericImGuiViewport Viewport`

### KSA.IChannel

- `bool IsPlaying()`
- `bool IsVirtual()`
- `void ApplyParameters()`
- `void SetParameter(KSA.KeyHash, float)`
- `void SetPaused(bool)`
- `void SetSpatialAudio(KSA.SpatialAudio)`
- `void Stop(bool)`
- `void set_PitchMultiplier(float)`

### KSA.IFollowable

- `KSA.OrbitView get_OrbitView()`

### KSA.IGameViewport

- `KSA.Camera get_BaseCamera()`
- `KSA.FixedController get_FixedController()`
- `KSA.OrbitController get_OrbitController()`
- `uint get_ImGuiId()`
- `void SetCameraMode(KSA.CameraMode)`
- `void SetName(string)`
- `void set_ImGuiId(uint)`

### KSA.IObjectId

- `string get_Id()`

### KSA.IOrbiter

*referenced as a type only*

### KSA.IOrientation

*referenced as a type only*

### KSA.IParentBody

- `Brutal.Numerics.double3 GetAngularVelocityCce()`
- `Brutal.Numerics.double3 GetAngularVelocityCci()`
- `Brutal.Numerics.doubleQuat GetCce2Cci()`
- `KSA.CopyOnWriteList`1<KSA.IOrbiter> get_Children()`
- `double get_Mu()`

### KSA.IPosition

- `Brutal.Numerics.double3 GetPositionEcl()`

### KSA.IRadius

*referenced as a type only*

### KSA.ISubstanceStore

*referenced as a type only*

### KSA.IVASeat

- `KSA.KeyHash AssignedKittenHash`

### KSA.IVelocity

- `Brutal.Numerics.double3 GetVelocityEcl()`

### KSA.IViewport

- `Brutal.ImGuiApi.ImTextureRef get_ImGuiTexture()`
- `Brutal.Numerics.float2 get_Position()`
- `KSA.Camera GetCamera()`
- `KSA.CameraMode get_Mode()`
- `KSA.Rendering.RenderTarget get_OffscreenTarget()`
- `KSA.ViewportOptionFlags get_OptionFlags()`
- `KSA.ViewportType get_Type()`
- `bool RequestResize(Brutal.Numerics.int2)`
- `bool get_Visible()`
- `int get_Height()`
- `int get_ShaderSlot()`
- `int get_Width()`
- `string get_Name()`
- `void SetPosition(Brutal.Numerics.float2)`
- `void SetVisible(bool)`

### KSA.ImGuiWindow

- `bool get_IsShown()`
- `void DrawContent(KSA.IViewport)`

### KSA.InertMass

- `KSA.OffsetMassProperties MassPropertiesAsmb`

### KSA.Input

- `KSA.BindingValue ValueOf(KSA.InputAction)`
- `string GetAssignmentString(KSA.InputAction)`

### KSA.InputAction

*referenced as a type only*

### KSA.InputEvents

- `TypedBuffer`1<AeroDumpData> AeroDumpBuffer`
- `TypedBuffer`1<FlightComputerInputData> FlightComputerInputBuffer`
- `TypedBuffer`1<TeleportInputData> TeleportInputBuffer`
- `TypedBuffer`1<VehicleInputData> VehicleInputBuffer`

### KSA.InputEvents+AeroDumpData

- `KSA.PartTree Tree`

### KSA.InputEvents+FlightComputerInputData

- `KSA.Vehicle Vehicle`
- `System.Enum EnumValue`

### KSA.InputEvents+TeleportInputData

- `KSA.Orbit Orbit`
- `KSA.Vehicle Vehicle`
- `System.Nullable`1<Brutal.Numerics.double3> BodyRates`
- `System.Nullable`1<Brutal.Numerics.doubleQuat> Body2Cce`

### KSA.InputEvents+TypedBuffer`1

*referenced as a type only*

### KSA.InputEvents+VehicleInputData

- `Brutal.GlfwApi.GlfwKeyAction KeyAction`
- `KSA.InputAction Action`
- `KSA.Vehicle Vehicle`

### KSA.JobSystems

- `Brutal.Concurrency.Jobs.JobScheduler VehicleSolver`

### KSA.KeyBindingValue

- `Brutal.GlfwApi.GlfwKey get_Key()`

### KSA.KeyedTemplate

- `string get_Key()`

### KSA.KinematicStates

- `Brutal.Numerics.double3 AngularVelocityPhys`
- `Brutal.Numerics.double3 PositionPhys`
- `Brutal.Numerics.double3 VelocityPhys`
- `Brutal.Numerics.doubleQuat Body2Phys`

### KSA.KittenDeathCause

*referenced as a type only*

### KSA.KittenEva

- `void .ctor(KSA.CelestialSystem, string, Brutal.Numerics.doubleQuat, Brutal.Numerics.double3, KSA.IParentBody, string, KSA.Part, KSA.Orbit)`

### KSA.KittenRosterData

- `KSA.KittenRosterEntryData Find(KSA.KeyHash)`
- `System.Collections.Generic.List`1<KSA.KittenRosterEntryData> Kittens`
- `void EnsureAvailableKitten()`

### KSA.KittenRosterEntryData

- `KSA.KeyHash NameHash`
- `bool Kia`
- `bool Retired`
- `bool get_AssignedToVehicle()`
- `string Name`
- `void StartMission(string)`

### KSA.LandmarkReference

- `bool IsLaunchPad`

### KSA.Liquid

- `float StorageDensity`
- `float StorageTemperature`

### KSA.LocationReference

- `KSA.StaticObject GetStaticObject()`
- `void GetAxesCcf(ref Brutal.Numerics.double3, ref Brutal.Numerics.double3, ref Brutal.Numerics.double3)`

### KSA.LookupCollection`1

*referenced as a type only*

### KSA.MagnetosphereReference

- `Brutal.Numerics.double3 ToMag(Brutal.Numerics.double3)`
- `Brutal.Numerics.double3 get_OffsetCcf()`
- `Brutal.Numerics.doubleQuat get_Mag2Ccf()`
- `KSA.DoubleReference EquatorialFieldMicroTesla`
- `System.Collections.Generic.List`1<KSA.RadiationBeltReference> Belts`

### KSA.ManualControlInputs

*referenced as a type only*

### KSA.MassProperties

- `BepuUtilities.Symmetric3x3 Inertia`
- `KSA.MassProperties Scale(float)`
- `float Mass`

### KSA.MeshViewModule

*referenced as a type only*

### KSA.Mod

- `string get_DirectoryPath()`
- `string get_Id()`

### KSA.ModEntry

- `bool Enabled`
- `string get_Id()`

### KSA.ModLibrary

- `!!0 Get<1>(string)`
- `KSA.Mod Find(string)`
- `KSA.ModManifest Manifest`
- `bool TryGet<1>(string, ref !!0)`
- `string get_LocalModsFolderPath()`

### KSA.ModManifest

- `System.Collections.Generic.List`1<KSA.ModEntry> get_Mods()`

### KSA.ModuleBase

- `KSA.Part get_Parent()`
- `string TemplateId`

### KSA.ModuleBase+TemplateDataBase

*referenced as a type only*

### KSA.ModuleList

- `System.Span`1<!!0> Get<1>()`
- `bool HasAny<1>()`

### KSA.ModuleStateList

*referenced as a type only*

### KSA.ModuleStateful`4

*referenced as a type only*

### KSA.ModuleStateful`4+StateList

*referenced as a type only*

### KSA.ModuleStateful`4+StateList+ModuleAndAllMutableStatesRef

*referenced as a type only*

### KSA.ModuleStateful`4+StateList+ModuleAndAllStatesEnumerator

*referenced as a type only*

### KSA.ModuleStateful`4+StateList+ModuleAndAllStatesRef

*referenced as a type only*

### KSA.Module`1

*referenced as a type only*

### KSA.Module`1+List

*referenced as a type only*

### KSA.Mole

- `KSA.Gas get_Gas()`
- `KSA.Liquid get_Liquid()`
- `float ConsumeStored(ref KSA.MoleState, float)`
- `float ContainerVolume`
- `float GetPressure(float)`

### KSA.MoleGlobalState

- `bool ValuesUpdated`

### KSA.MoleState

- `float Mass`

### KSA.MultiSound

- `System.Collections.Generic.List`1<KSA.DataReference`1<KSA.SoundBehavior>> Sounds`

### KSA.NozzlePerformance

- `float ActualExhaustVelocity`
- `float ExhaustArea`
- `float MassFlowRate`

### KSA.OffsetMassProperties

- `KSA.MassProperties Props`

### KSA.OpaquePrePassData

*referenced as a type only*

### KSA.Orbit

- `Brutal.Numerics.byte4 OrbitLineColor`
- `KSA.IParentBody get_Parent()`
- `KSA.Orbit CreateFromStateCci(KSA.IParentBody, KSA.UniverseTime, Brutal.Numerics.double3, Brutal.Numerics.double3, Brutal.Numerics.byte4)`
- `double get_Apoapsis()`
- `double get_Eccentricity()`
- `double get_Periapsis()`
- `ref KSA.StateVectors get_StateVectors()`

### KSA.OrbitController

- `double Azimuth`
- `double DistancePower`
- `double Elevation`

### KSA.OrbitView

- `double Azimuth`
- `double DistancePower`
- `double Elevation`
- `void .ctor(KSA.CameraReferenceFrame)`

### KSA.Part

- `Brutal.Numerics.double3 PositionEgo(ref Brutal.Numerics.double4x4)`
- `Brutal.Numerics.double3 PositionVehicleAsmbOffset(Brutal.Numerics.double3)`
- `Brutal.Numerics.double3 get_PositionParentAsmb()`
- `Brutal.Numerics.double3 get_PositionVehicleAsmb()`
- `Brutal.Numerics.double3 get_Scale()`
- `Brutal.Numerics.double4x4 MatrixAsmb2Ego(ref Brutal.Numerics.double4x4)`
- `Brutal.Numerics.doubleQuat get_Asmb2ParentAsmb()`
- `Brutal.Numerics.doubleQuat get_Asmb2ParentAsmbSafe()`
- `Brutal.Numerics.doubleQuat get_Asmb2VehicleAsmb()`
- `Connector[] Connectors`
- `KSA.ModuleList Modules`
- `KSA.ModuleList get_SubtreeModules()`
- `KSA.Part TreeParent`
- `KSA.Part get_FullPart()`
- `KSA.PartTemplate Template`
- `KSA.PartTree Tree`
- `System.ReadOnlySpan`1<KSA.Part> get_SubParts()`
- `System.ValueTuple`2<Brutal.Numerics.double3, Brutal.Numerics.double3> get_BoundingBoxPartAsmb()`
- `System.ValueTuple`2<Brutal.Numerics.double3, Brutal.Numerics.double3> get_BoundingBoxVehicleAsmb()`
- `bool RayCastEgo(ref Brutal.Numerics.double4x4, KSA.Ray, ref double, ref double, ref Brutal.Numerics.double3, ref Brutal.Numerics.double3, ref Brutal.Numerics.double3, ref Brutal.Numerics.double3, ref KSA.Part, ref KSA.Part)`
- `bool get_Grabbed()`
- `bool get_IsAttachedInternal()`
- `double get_CrashTolerancePascals()`
- `float ComputeSubtreeInertMass()`
- `string get_Id()`
- `uint InstanceId`
- `void ResetCachedPosMatrixValues()`
- `void SetInertMassPropertiesAsmb(ref KSA.OffsetMassProperties)`
- `void UpdateBounds()`
- `void set_Asmb2ParentAsmb(Brutal.Numerics.doubleQuat)`
- `void set_Asmb2ParentAsmbSafe(Brutal.Numerics.doubleQuat)`
- `void set_PositionParentAsmb(Brutal.Numerics.double3)`
- `void set_PositionParentAsmbSafe(Brutal.Numerics.double3)`
- `void set_Scale(Brutal.Numerics.double3)`

### KSA.Part+Connection

- `IConnector OtherConnector(IConnector)`
- `KSA.Part OtherPart(KSA.Part)`

### KSA.Part+Connection+IConnector

*referenced as a type only*

### KSA.Part+Connector

- `Brutal.Numerics.double3 PositionEgo(ref Brutal.Numerics.double4x4)`
- `Brutal.Numerics.double3 get_PositionVehicleAsmb()`
- `Brutal.Numerics.doubleQuat get_Asmb2VehicleAsmb()`
- `Connection Connection`
- `Flag Flags`
- `KSA.Part get_ConnectionPart()`
- `bool CanConnect(Connector)`
- `string Id`

### KSA.Part+Connector+Flag

*referenced as a type only*

### KSA.Part+Connector+TemplateBase

- `Flag Flags`

### KSA.PartFailure

- `bool TrippedTheFragmentGuard(int, int)`

### KSA.PartFailureEvent

- `System.Collections.Generic.List`1<KSA.Part> FailedParts`
- `bool DestroyWholeVehicle`
- `void .ctor()`

### KSA.PartModel

- `KSA.PartModel Get(Template)`
- `void AddInstance(PerInstanceData, KSA.IViewport, int)`

### KSA.PartModel+PerInstanceData

- `Brutal.Numerics.float4x4 ModelMatrix`

### KSA.PartModelModule

*referenced as a type only*

### KSA.PartModelModule+Template

*referenced as a type only*

### KSA.PartModelRenderer

- `void UpdateRenderData(KSA.IViewport, int)`

### KSA.PartTemplate

- `System.Collections.Generic.List`1<KSA.EditorTag> EditorTags`
- `System.Collections.Generic.List`1<KSA.TransformDataReference`1<KSA.SubPartTemplate>> SubPartInstances`
- `System.Collections.Generic.List`1<TemplateBase> Connectors`
- `System.Collections.Generic.List`1<TemplateDataBase> Components`
- `bool get_IsHidden()`

### KSA.PartTree

- `KSA.Aero.Aerodynamics get_Aerodynamics()`
- `KSA.ModuleList Modules`
- `KSA.ModuleStateList States`
- `KSA.OffsetMassProperties ComputeInertMassPropertiesAsmb()`
- `KSA.Part get_Root()`
- `KSA.PartTree DeepCopy()`
- `KSA.ResourceGroupList ResourceGroupList`
- `KSA.SequenceList SequenceList`
- `KSA.SequencePerformanceList PerformanceSequences`
- `KSA.Vehicle OwningVehicle`
- `List<KSA.Control> Controls`
- `StateList<KSA.Mole, KSA.MoleState, KSA.MoleGlobalState, KSA.EmptyStruct> Moles`
- `StateList<KSA.RocketNozzle, KSA.RocketNozzleState, KSA.EmptyStruct, KSA.RocketNozzleFxState> RocketNozzles`
- `System.ReadOnlySpan`1<KSA.ISubstanceStore> get_SubstanceStores()`
- `System.ReadOnlySpan`1<KSA.Part> get_Parts()`
- `VehicleDents Dents`
- `bool get_IsRebuildingAerodynamics()`
- `float get_EngineThrottleMin()`
- `int get_Count()`
- `void ComposeRenderData(ref Brutal.Numerics.double4x4, bool, KSA.IViewport, int)`
- `void EnsureDerived(KSA.DerivedData)`
- `void MarkDerivedDirty(KSA.DerivedData)`
- `void RecomputeAllDerivedData()`
- `void RecomputeTotalFillFraction()`
- `void RefreshStaticMass()`
- `void UpdateRenderData(ref Brutal.Numerics.double4x4, bool, KSA.IViewport, int)`

### KSA.PerAxisAttitudeControlSystem

- `KSA.AttitudeControlSystem X`
- `KSA.AttitudeControlSystem Y`
- `KSA.AttitudeControlSystem Z`

### KSA.PhysicalAtmosphere

- `KSA.AtmosphericMixture Mixture`
- `double ComputeDensityAtAltitude(double)`
- `double ComputePressureAtAltitude(double)`
- `double ComputeTemperatureAtAltitude(double)`
- `double Height`

### KSA.PhysicalAtmosphereReference

- `KSA.PressureReference SeaLevelPressure`
- `System.Collections.Generic.List`1<KSA.AtmosphereTemperaturePoint> TemperatureProfile`

### KSA.PhysicsBubble

- `bool _forceOffRails`

### KSA.PhysicsEnvironment

- `bool InPhysicsRadius`
- `float AtmosphericDensity`
- `float SpeedOfSound`

### KSA.PhysicsStates

- `KSA.Disturbances ComputeDerivatives(ref KSA.BubbleOrigin, ref KSA.KinematicStates, ref KSA.VehicleProperties, ref KSA.PhysicsEnvironment, double, double, Brutal.Numerics.double3, Brutal.Numerics.double3, System.ReadOnlySpan`1<KSA.ActiveNozzle>, System.ReadOnlySpan`1<KSA.ActiveChute>, KSA.PartTree)`
- `KSA.Orbit ComputeOrbit(Brutal.Numerics.byte4)`
- `ref KSA.BubbleOrigin Origin`
- `ref KSA.KinematicStates Kinematic`
- `ref KSA.PhysicsEnvironment Environment`
- `ref KSA.VehicleProperties Props`
- `void GetStatesCcf(ref KSA.BubbleOrigin, ref KSA.KinematicStates, ref Brutal.Numerics.double3, ref Brutal.Numerics.double3, ref Brutal.Numerics.doubleQuat)`
- `void UpdateFromAnalytic(KSA.Orbit, ref KSA.StateVectors, Brutal.Numerics.doubleQuat, Brutal.Numerics.double3, KSA.Situation)`

### KSA.PlanetMapExporter

- `Brutal.ImGuiApi.ImTextureRef[] get_PlanetMapImGuiIds()`
- `bool Enabled`
- `void .ctor(Core.Renderer, KSA.PlanetRenderer, ViewportResolution)`
- `void Dispose()`
- `void OnFrame(KSA.Celestial, PushConstData)`
- `void Render(Brutal.VulkanApi.CommandBuffer, KSA.Celestial, KSA.IViewport, int)`
- `void SetMapLightingEnabled(bool)`
- `void SetViewportMax(Brutal.Numerics.float2)`
- `void SetViewportMin(Brutal.Numerics.float2)`
- `void ToggleEnabled()`

### KSA.PlanetMapExporter+ViewportResolution

*referenced as a type only*

### KSA.PlanetRenderer

- `Brutal.Numerics.float4x4 GetRenderTextureMatrix(KSA.Camera)`
- `void ProcessExporter(Brutal.VulkanApi.CommandBuffer, KSA.Celestial, KSA.IViewport, int)`

### KSA.PlanetTransparenciesRenderer

- `KSA.Atmosphere.Rendering.CloudRenderer GetCloudRenderer()`

### KSA.PlumeTrailEmitterFrame

- `void .ctor(Brutal.Numerics.double3, Brutal.Numerics.double3, Brutal.Numerics.doubleQuat, Brutal.Numerics.double3, double)`

### KSA.PlumeTrailEmitterState

- `void .ctor()`

### KSA.Popup

- `bool Active`
- `bool get_AnyOpen()`

### KSA.PrePassData

- `Brutal.VulkanApi.VkExtent2D get_Extent()`
- `KSA.Rendering.RenderImage get_DepthTextureForSampling()`
- `KSA.Rendering.RenderImage get_NormalTextureForSampling()`
- `KSA.Rendering.RenderImage get_RoughnessTextureForSampling()`
- `KSA.Rendering.TargetImage[] get_ColorTargets()`

### KSA.PrePassRenderer

- `KSA.OpaquePrePassData OpaquePrePassData`

### KSA.PressureReference

- `double op_Implicit(KSA.PressureReference)`

### KSA.ProfilerWindowBase

- `double TicksToMs(long)`

### KSA.Program

- `Brutal.VulkanApi.VkSampler get_LinearClampedSampler()`
- `Brutal.VulkanApi.VkSampler get_PointClampedSampler()`
- `Core.Renderer GetRenderer()`
- `KSA.AtmosphereRenderer get_PlanetAtmosphereRenderer()`
- `KSA.Camera GetMainCamera()`
- `KSA.Camera GetRenderCamera()`
- `KSA.Celestial FindNearbyCelestial(KSA.Camera)`
- `KSA.GizmosRenderer GizmosRenderer`
- `KSA.GpuTextureSystem TextureSystem`
- `KSA.IGameViewport get_MainViewport()`
- `KSA.PlanetRenderer GetPlanetRenderer()`
- `KSA.PrePassRenderer PrePassRenderer`
- `KSA.Program get_Instance()`
- `KSA.Rendering.Lighting.ILightSystem LightSystem`
- `KSA.Rendering.Particles.ParticleSystem`2<KSA.Rendering.Particles.ParticleUpdateData, KSA.Rendering.Particles.ParticleRenderData> ParticleSystem`
- `KSA.Vehicle get_ControlledVehicle()`
- `KSA.VehicleEditor Editor`
- `System.ReadOnlySpan`1<KSA.Vehicle> get_VehiclesInFrame()`
- `bool IsControlledVehicleActive`
- `bool get_DrawUI()`
- `double GetCurrentAltitudeKm(KSA.Camera)`
- `double GetPlayerDeltaTime()`
- `int ResourceFrameIndex`
- `void OnGameLoaded()`
- `void SetCameraUbo(KSA.IViewport)`
- `void UpdateShaderData(double, KSA.IViewport)`
- `void set_ControlledVehicle(KSA.Vehicle)`

### KSA.QuaternionEx

- `Brutal.Numerics.doubleQuat CreateFromXyzRadians(Brutal.Numerics.double3)`
- `Brutal.Numerics.doubleQuat Inverse(Brutal.Numerics.doubleQuat)`

### KSA.Radiation

- `KSA.BeltDoseRate ComputeBeltDoseRate(System.Collections.Generic.List`1<KSA.RadiationBeltReference>, double, double, double, double)`
- `KSA.DoseRates ComputeDoseRates(KSA.IParentBody, Brutal.Numerics.double3, Brutal.Numerics.double3, double)`
- `double ComputeL(Brutal.Numerics.double3, double, ref double)`

### KSA.RadiationBeltReference

- `void .ctor(double, double, double, double)`

### KSA.Ray

- `Brutal.Numerics.double3 Direction`
- `Brutal.Numerics.double3 Origin`

### KSA.Reaction

*referenced as a type only*

### KSA.Rendering.BarrierBatch

- `bool Add(KSA.Rendering.RenderImage, KSA.Rendering.ImageBarrierInfo, int, bool, bool)`
- `void .ctor(System.Span`1<Brutal.VulkanApi.VkImageMemoryBarrier2>)`
- `void .ctor(System.Span`1<Brutal.VulkanApi.VkMemoryBarrier2>, System.Span`1<Brutal.VulkanApi.VkBufferMemoryBarrier2>, System.Span`1<Brutal.VulkanApi.VkImageMemoryBarrier2>)`
- `void Add(ref Brutal.VulkanApi.VkMemoryBarrier2)`
- `void SubmitAndFlush(Brutal.VulkanApi.CommandBuffer)`

### KSA.Rendering.ComputePipelineWrapper

- `bool get_IsValid()`
- `void .ctor(System.Span`1<KSA.Rendering.IRenderImage>, System.Span`1<KSA.Rendering.IRenderImage>, System.Span`1<KSA.Rendering.IRenderImage>, System.Span`1<KSA.Rendering.IRenderImage>, KSA.ShaderReference, System.Span`1<Brutal.VulkanApi.VkDescriptorSetLayout>, System.Span`1<Brutal.VulkanApi.VkPushConstantRange>, int, Core.Renderer, string, Brutal.VulkanApi.VkSampler, Brutal.VulkanApi.VkSampler, Brutal.VulkanApi.VkShaderStageFlags, System.Span`1<Brutal.VulkanApi.VkImageView>, System.Span`1<Brutal.VulkanApi.VkBuffer>, System.Nullable`1<Brutal.VulkanApi.VkSpecializationInfo>, System.Span`1<KSA.Rendering.IRenderImage>, System.Span`1<KSA.Rendering.IRenderImage>, System.Span`1<Brutal.VulkanApi.VkBuffer>, System.Span`1<KSA.Rendering.IRenderImage>, Brutal.VulkanApi.VkSampler, System.Span`1<Brutal.VulkanApi.VkBuffer>, System.Span`1<Brutal.ByteSize>, System.Nullable`1<Brutal.ShaderCApi.CompileOptions>, bool, KSA.Rendering.ComputePipelineWrapper, bool)`
- `void BindPipeline<1>(Brutal.VulkanApi.CommandBuffer, int, System.Span`1<Brutal.VulkanApi.VkDescriptorSet>, System.Span`1<Brutal.ByteSize32>, !!0)`
- `void Destroy(Brutal.VulkanApi.Device)`

### KSA.Rendering.IRenderImage

*referenced as a type only*

### KSA.Rendering.ImageBarrierInfo

*referenced as a type only*

### KSA.Rendering.ImageBarrierInfo+Presets

- `KSA.Rendering.ImageBarrierInfo ColorAttachmentWrite`
- `KSA.Rendering.ImageBarrierInfo SampledReadC`
- `KSA.Rendering.ImageBarrierInfo SampledReadVfc`
- `KSA.Rendering.ImageBarrierInfo StorageReadWriteC`

### KSA.Rendering.Lighting.ClusteredLightSystem

*referenced as a type only*

### KSA.Rendering.Lighting.ELightFlags

*referenced as a type only*

### KSA.Rendering.Lighting.ILightSystem

*referenced as a type only*

### KSA.Rendering.Lighting.Light

- `Brutal.Numerics.double3 Position`
- `Brutal.Numerics.float3 Color`
- `KSA.Rendering.Lighting.Light CreatePointLight(Brutal.Numerics.double3, float, Brutal.Numerics.float3, float, KSA.Rendering.Lighting.ELightFlags)`
- `float Intensity`
- `float Range`

### KSA.Rendering.Lighting.LightDebug

- `KSA.Vehicle Target`
- `System.Collections.Generic.List`1<KSA.Rendering.Lighting.Light> Lights`

### KSA.Rendering.Particles.ExplosionReference

*referenced as a type only*

### KSA.Rendering.Particles.ParticleEmitterReference

*referenced as a type only*

### KSA.Rendering.Particles.ParticleEmitter`2

*referenced as a type only*

### KSA.Rendering.Particles.ParticleEmitter`2+EmitterContext

*referenced as a type only*

### KSA.Rendering.Particles.ParticleEmitter`2+EmitterShapeInfo

*referenced as a type only*

### KSA.Rendering.Particles.ParticleEmitter`2+Handle

*referenced as a type only*

### KSA.Rendering.Particles.ParticleEmitter`2+ParticleSpawnInfo

*referenced as a type only*

### KSA.Rendering.Particles.ParticleRenderData

*referenced as a type only*

### KSA.Rendering.Particles.ParticleSystem`2

*referenced as a type only*

### KSA.Rendering.Particles.ParticleUpdateData

*referenced as a type only*

### KSA.Rendering.Planet.PlanetViewportData

*referenced as a type only*

### KSA.Rendering.Planet.PlanetViewportData+PushConstData

- `Brutal.Numerics.float4x4 MeshMatrix`
- `Brutal.Numerics.float4x4 TextureMatrix`

### KSA.Rendering.RenderImage

- `Brutal.VulkanApi.VkImageView get_ImageView()`
- `KSA.Rendering.RenderImage CreateColorStorage(RenderCore.IVulkanContext, string, Brutal.VulkanApi.VkExtent2D, Brutal.VulkanApi.VkFormat, int, int, KSA.Rendering.RenderImageViewMode, Brutal.VulkanApi.VkImageCreateFlags)`
- `void .ctor(ref KSA.Rendering.RenderImageCreateInfo)`
- `void Dispose()`

### KSA.Rendering.RenderImageCreateInfo

- `void .ctor()`
- `void set_Allocator(Brutal.VulkanApi.Abstractions.IImageAllocator)`
- `void set_Depth(int)`
- `void set_Device(Brutal.VulkanApi.Abstractions.DeviceEx)`
- `void set_Format(Brutal.VulkanApi.VkFormat)`
- `void set_Height(int)`
- `void set_Kind(KSA.Rendering.RenderImageKind)`
- `void set_Name(string)`
- `void set_Usage(Brutal.VulkanApi.VkImageUsageFlags)`
- `void set_Width(int)`

### KSA.Rendering.RenderImageKind

*referenced as a type only*

### KSA.Rendering.RenderImageViewMode

*referenced as a type only*

### KSA.Rendering.RenderTarget

- `Brutal.VulkanApi.VkExtent2D get_Extent()`
- `KSA.Rendering.RenderImage get_ColorImage()`
- `KSA.Rendering.RenderImage get_ColorMsaa()`
- `KSA.Rendering.RenderImage get_DepthImage()`

### KSA.Rendering.TargetImage

- `KSA.Rendering.RenderImage get_Output()`

### KSA.Rendering.Water.Data.OceanReference

- `KSA.DensityReference Density`
- `KSA.DistanceReference Level`

### KSA.ResourceGroupList

- `void CalculateStages(bool)`

### KSA.Rocket

- `System.ReadOnlySpan`1<KSA.RocketCore> get_Cores()`
- `float MinimumPulseTime`
- `int FindCoreIndex(KSA.RocketCore)`
- `void ComputeCoreConditions(float, System.Span`1<KSA.RocketCoreConditions>)`

### KSA.RocketControllerData

- `Brutal.Numerics.float3 ThrustMax`
- `KSA.RocketControllerData ComputeFromRockets(System.ReadOnlySpan`1<KSA.Rocket>, float, float)`
- `float MassFlowRateMax`
- `void ComputeFromRockets(System.ReadOnlySpan`1<KSA.Rocket>, float, float, float, ref KSA.RocketControllerData, ref KSA.RocketControllerData)`

### KSA.RocketCore

- `KSA.Reaction Reaction`
- `KSA.Rocket Rocket`
- `void RecomputeDesignConditions()`
- `void RefreshMaxMassFlowRate(ref KSA.RocketCoreConditions)`

### KSA.RocketCoreConditions

*referenced as a type only*

### KSA.RocketNozzle

- `KSA.VolumetricExhaustTemplate get_EffectiveVolumetricExhaust()`
- `ReactionPlume[] ReactionPlumes`
- `float UpdateState(ref KSA.RocketState, ref KSA.NozzlePerformance, float, ref KSA.RocketTickContext)`
- `void RecomputeVolumetricExhaustLimits(ref KSA.VolumetricExhaustInstance)`

### KSA.RocketNozzle+ReactionPlume

- `KSA.VolumetricExhaustTemplate VolumetricExhaust`
- `bool IsDefault`

### KSA.RocketNozzleFxState

- `KSA.VolumetricExhaustInstance VolumetricExhaust`

### KSA.RocketNozzleState

*referenced as a type only*

### KSA.RocketState

- `bool IsPropellantAvailable`
- `double ThrustTimeRemaining`
- `float Throttle`

### KSA.RocketTickContext

*referenced as a type only*

### KSA.ScaleFactors

- `double Scale`
- `void .ctor(double)`

### KSA.ScreenshotCapture

- `void Request(int, string)`

### KSA.Sequence

- `System.ReadOnlySpan`1<KSA.Part> get_Parts()`
- `bool Activated`
- `int Number`

### KSA.SequenceList

- `System.ReadOnlySpan`1<KSA.Sequence> get_Sequences()`
- `int GetNextSequenceNumber()`
- `int get_ActiveSequence()`
- `void ActivateNextSequence(KSA.Vehicle)`
- `void MoveSequence(KSA.Sequence, KSA.Sequence)`

### KSA.SequencePerformance

- `System.Collections.Generic.List`1<KSA.SequencePhaseInfo> Phases`
- `System.Collections.Generic.List`1<System.Collections.Generic.HashSet`1<KSA.Part>> PhaseEngineParts`
- `float WetMass`

### KSA.SequencePerformanceList

- `System.ReadOnlySpan`1<KSA.SequencePerformance> get_PerformanceSequences()`
- `bool get_IsDirty()`
- `float FindActiveSequenceDeltaV()`
- `float get_TotalDeltaV()`
- `void RecomputeForFlight(float)`
- `void SetDirty()`

### KSA.SequencePhaseInfo

- `float Duration`
- `float MassFlowRate`
- `float Thrust`

### KSA.SerializedId

- `string get_Id()`

### KSA.ShaderReference

- `System.Nullable`1<Brutal.VulkanApi.VkShaderModule> get_Shader()`

### KSA.ShapesUnlock

*referenced as a type only*

### KSA.SievertsPerSecond

- `KSA.SievertsPerSecond op_Addition(KSA.SievertsPerSecond, KSA.SievertsPerSecond)`
- `void .ctor(double)`

### KSA.SignalStatus

*referenced as a type only*

### KSA.SimSpeed

- `void .ctor(double)`

### KSA.SimStep

- `KSA.UniverseTime get_NextTime()`
- `double get_DeltaTime()`

### KSA.Situation

*referenced as a type only*

### KSA.SituationEx

- `bool HasAnyContact(KSA.Situation)`
- `bool IsOnRails(KSA.Situation)`

### KSA.SolidMotor

*referenced as a type only*

### KSA.SoundBehavior

- `void Play(KSA.SpatialAudio, float, ref KSA.IChannel, bool)`

### KSA.SoundReference

- `KSA.DataReference`1<KSA.SpatialSoundData> SpatialSoundData`

### KSA.SpatialAudio

- `double Distance()`
- `void .ctor(Brutal.Numerics.double3, Brutal.Numerics.double3, double)`

### KSA.SpatialSoundData

*referenced as a type only*

### KSA.SphericalTankTemplate

- `KSA.DistanceReference OuterRadius`
- `KSA.DistanceReference WallThickness`

### KSA.StateVectors

- `Brutal.Numerics.double3 PositionCci`
- `KSA.UniverseTime StateTime`

### KSA.StaticObject

- `KSA.StaticObjectTemplate Template`
- `double get_GroundOffset()`

### KSA.StaticObjectTemplate

- `System.Collections.Generic.List`1<KSA.TransformDataReference`1<KSA.StaticSubObjectTemplate>> SubObjectInstances`
- `System.Collections.Generic.List`1<Template> Colliders`

### KSA.StaticSubObjectTemplate

- `System.Collections.Generic.List`1<Template> Colliders`

### KSA.StellarBody

*referenced as a type only*

### KSA.StructuralLoad

- `double MaxDynamicPressure`
- `double MaxGLoad`
- `double PeakDynamicPressure`
- `double PeakGLoad`
- `double get_GLoadFraction()`

### KSA.SubPartTemplate

*referenced as a type only*

### KSA.SubstanceLibrary

- `KSA.Reaction TryGetReaction(KSA.KeyHash)`

### KSA.SubstancePhase

- `string Name`

### KSA.SunbloomRenderer

- `void Render(Brutal.VulkanApi.CommandBuffer, KSA.IViewport, int)`

### KSA.Tank

- `System.Collections.Generic.List`1<KSA.Mole> Moles`
- `float ComputeSubstanceMass(System.ReadOnlySpan`1<KSA.MoleState>)`
- `float RatedPressure`
- `float StorageVolume`

### KSA.TextureReference

- `int get_BindlessHandle()`

### KSA.ThermalCore

*referenced as a type only*

### KSA.ThermalCoreConfig

- `float ChamberPressureMax`

### KSA.ThrusterController

- `KSA.Rocket[] Rockets`
- `float MinimumPulseTime`

### KSA.ThrusterMapFlags

*referenced as a type only*

### KSA.TimedAlert

- `void Create(string, Brutal.Numerics.byte4, double)`
- `void CreateWarning(string, double)`

### KSA.Transform3D

- `Brutal.Numerics.double3 get_PositionEcl()`
- `Brutal.Numerics.doubleQuat LocalRotation`
- `void set_PositionEcl(Brutal.Numerics.double3)`

### KSA.TransformDataReference`1

*referenced as a type only*

### KSA.TransformReference

- `Brutal.Numerics.double3 get_PositionValue()`
- `Brutal.Numerics.doubleQuat get_RotationValue()`
- `void .ctor()`
- `void set_ScaleValue(Brutal.Numerics.double3)`

### KSA.UncompressedSave

- `KSA.GameSave Make(string)`

### KSA.Universe

- `KSA.CelestialSystem get_CurrentSystem()`
- `KSA.KittenRosterData get_KittenRoster()`
- `KSA.SimStep GetLastSimStep()`
- `KSA.SimStep GetNextSimStep()`
- `KSA.UniverseTime GetElapsedTime()`
- `bool IsPaused()`
- `bool get_IsAutoWarpActive()`
- `double GetAchivedSpeedFraction()`
- `double GetElapsedSeconds()`
- `double get_SimulationSpeed()`
- `void AutoWarpStop(bool)`
- `void AutoWarpTo(KSA.UniverseTime, double, bool)`
- `void DestroyVehicle(KSA.Vehicle, KSA.CrewDisposition, KSA.KittenDeathCause)`
- `void DestroyVehicleFromEvent(KSA.Vehicle, KSA.VehicleDestructionEvent)`
- `void SetSimulationSpeed(KSA.SimSpeed)`

### KSA.UniverseTime

- `KSA.UniverseTime op_Subtraction(KSA.UniverseTime, KSA.UniverseTime)`
- `System.Int128 get_Nanoseconds()`
- `bool Equals(KSA.UniverseTime)`
- `double Seconds()`
- `void .ctor(double)`

### KSA.Vector3Reference

- `Brutal.Numerics.double3 ToDouble3()`
- `Brutal.Numerics.double3 op_Implicit(KSA.Vector3Reference)`

### KSA.Vehicle

- `Brutal.Numerics.byte4 get_OrbitColor()`
- `Brutal.Numerics.double3 get_AccelerationBody()`
- `Brutal.Numerics.double3 get_AngularAccelerationBody()`
- `Brutal.Numerics.double3 get_BodyRates()`
- `Brutal.Numerics.double3 get_CenterOfMassAsmb()`
- `Brutal.Numerics.double3 get_MassToGeometryAsmb()`
- `Brutal.Numerics.double4x4 GetMatrixAsmb2Ego(Brutal.Numerics.double3)`
- `Brutal.Numerics.double4x4 GetMatrixAsmb2Ego(KSA.Camera)`
- `Brutal.Numerics.doubleQuat ComputeBody2Cce(Brutal.Numerics.double3, Brutal.Numerics.double3)`
- `Brutal.Numerics.doubleQuat get_Asmb2Ego()`
- `Brutal.Numerics.doubleQuat get_Body2Cce()`
- `Brutal.Numerics.doubleQuat get_Helm2Body()`
- `Brutal.Numerics.float3 get_BoundingBoxHalfExtentsAsmb()`
- `Connector get_ControlConnector()`
- `InitialKinematicState GetInitialKinematicStateForLocation(KSA.Celestial, KSA.UniverseTime, double, double, Brutal.Numerics.double3, Brutal.Numerics.double3, Brutal.Numerics.double3, Brutal.Numerics.byte4)`
- `KSA.CommsSignal Signal`
- `KSA.ControlAuthority get_Authority()`
- `KSA.CrewSeatResult AddCrewToFirstAvailableSeat(KSA.KeyHash)`
- `KSA.FlightComputer get_FlightComputer()`
- `KSA.FlightPlan get_FlightPlan()`
- `KSA.IParentBody get_Parent()`
- `KSA.IVASeat GetFirstAvailableSeat()`
- `KSA.Orbit get_Orbit()`
- `KSA.Part get_ControlPart()`
- `KSA.PartTree get_Parts()`
- `KSA.PhysicsStates GetPhysicsStatesMutable()`
- `KSA.Situation get_Situation()`
- `KSA.ThrusterMapFlags GetThrusterFlags()`
- `KSA.Vehicle CreateVehicle(KSA.CelestialSystem, Brutal.Numerics.doubleQuat, Brutal.Numerics.double3, KSA.IParentBody, string, KSA.Part, KSA.Orbit)`
- `KSA.Vehicle get_BubbleLeader()`
- `bool IsAnyEngineActive()`
- `bool IsAnyEnginePropellantAvailable()`
- `bool IsSet<1>(!!0, bool)`
- `bool get_HasPhysicsBubble()`
- `bool get_IsControllable()`
- `bool get_IsDebris()`
- `bool get_IsDisposed()`
- `bool get_IsEditedVehicle()`
- `bool get_ShowGroundTrack()`
- `double GetRadarAltitude()`
- `float GetManualThrottle()`
- `float GetMinThrottle()`
- `float get_PropellantMass()`
- `float get_TotalMass()`
- `int get_BubbleVehicleCount()`
- `ref KSA.BubbleOrigin get_BubbleOrigin()`
- `ref KSA.MassProperties get_TotalMassPropsBody()`
- `ref KSA.PhysicsEnvironment get_PhysicsEnvironment()`
- `ref KSA.StructuralLoad get_StructuralLoad()`
- `ref KSA.VehicleProperties get_Props()`
- `void PrepareWorker(KSA.SimStep)`
- `void ProcessInput(KSA.InputAction, Brutal.GlfwApi.GlfwKeyAction, Brutal.GlfwApi.GlfwModifier)`
- `void RecomputeMassAfterSupplyChange()`
- `void RefillConsumables()`
- `void SetControlPart(KSA.Part, Connector)`
- `void SetFlightPlan(KSA.FlightPlan)`
- `void SetStabilization(bool)`
- `void TakeOffRails()`
- `void TeleportToLocation(KSA.Celestial, double, double)`
- `void UpdateAfterPartTreeModification()`
- `void UpdateRenderData(KSA.IViewport, int)`
- `void set_ShowGroundTrack(bool)`

### KSA.Vehicle+InitialKinematicState

- `Brutal.Numerics.doubleQuat Body2Cce`
- `KSA.Orbit Orbit`

### KSA.VehicleDestructionCause

*referenced as a type only*

### KSA.VehicleDestructionEvent

- `KSA.VehicleDestructionCause Cause`
- `float PeakDynamicPressure`
- `float PeakGLoad`
- `void .ctor()`

### KSA.VehicleEditingSpace

- `Brutal.Numerics.double4x4 GetMatrixAsmb2Ego(KSA.Camera)`
- `System.ReadOnlySpan`1<KSA.Part> get_AllParts()`

### KSA.VehicleEditor

- `KSA.Part Highlighted`
- `KSA.VehicleEditingSpace EditingSpace`
- `System.Collections.Generic.List`1<KSA.PartTree> UnattachedPartTrees`

### KSA.VehicleEngine

*referenced as a type only*

### KSA.VehicleProperties

- `Brutal.Numerics.float3 get_CenterOfMassAsmb()`
- `KSA.BoundingBoxCdA AerodynamicCdABody`
- `KSA.OffsetMassProperties InertMassPropsAsmb`
- `KSA.OffsetMassProperties TotalMassPropsAsmb`
- `KSA.OffsetMassProperties TotalMassPropsInvAsmb`
- `float MotionlessTime`
- `float TotalPropellantMass`
- `float TotalSurfaceArea`
- `float get_TotalMass()`
- `void RecomputeMassProperties(System.ReadOnlySpan`1<KSA.ISubstanceStore>, System.ReadOnlySpan`1<KSA.MoleState>)`
- `void SetOnRails(bool)`

### KSA.VehicleReferenceFrame

*referenced as a type only*

### KSA.VehicleReferenceFrameEx

- `Brutal.Numerics.double3 QuaternionToEulerAngles(KSA.VehicleReferenceFrame, Brutal.Numerics.doubleQuat)`
- `Brutal.Numerics.doubleQuat GetEclBody2Cci(Brutal.Numerics.doubleQuat)`

### KSA.VehicleSave

- `KSA.PartTree Load(KSA.IViewport)`
- `KSA.VehicleSaveData get_VehicleSaveData()`

### KSA.VehicleSaveData

- `string Character`

### KSA.VehicleSaves

- `System.ReadOnlySpan`1<KSA.VehicleSave> AsSpan()`
- `void Refresh()`

### KSA.VehicleUpdateState

- `KSA.FlightComputerOutput FlightComputerOutput`
- `KSA.PartFailureEvent PartFailureEvent`
- `bool AnyActuatorActive()`

### KSA.ViewProjection

- `Brutal.Numerics.float4x4 viewProjection`

### KSA.ViewportBase

*referenced as a type only*

### KSA.ViewportOptionFlags

*referenced as a type only*

### KSA.ViewportRegistry

- `System.ReadOnlySpan`1<KSA.IGameViewport> get_GameViews()`
- `bool TryOpenSecondaryViewport(ref KSA.IGameViewport)`
- `int get_AvailableSecondaryCount()`
- `void ReleaseSecondaryViewport(KSA.IGameViewport)`

### KSA.ViewportType

*referenced as a type only*

### KSA.VolumetricCloudReference

- `KSA.DataReference`1<KSA.TextureReference> Texture`

### KSA.VolumetricExhaustInstance

- `void .ctor(KSA.VolumetricExhaustTemplate)`

### KSA.VolumetricExhaustTemplate

*referenced as a type only*

### KSA.VolumetricTrailRenderer

- `float ErosionEdgeSharpness`
- `float ErosionMaxDepth`
- `float SkyAmbientBrightness`
- `int SelfShadowStepCount`
- `void SubmitEmitter(KSA.PlumeTrailEmitterState, KSA.Celestial, ref KSA.PlumeTrailEmitterFrame, Brutal.Numerics.double3, Brutal.Numerics.double3, float, float, Brutal.Numerics.float3, float, float, bool, bool)`

## StarMap.API

### StarMap.API.Services.IModMenuService

- `System.IDisposable AddModMenuItem(string, System.Action)`

### StarMap.API.StarMapAfterGuiAttribute

- `void .ctor()`

### StarMap.API.StarMapAfterOnFrameAttribute

- `void .ctor()`

### StarMap.API.StarMapAllModsLoadedAttribute

- `void .ctor()`

### StarMap.API.StarMapBeforeGuiAttribute

- `void .ctor()`

### StarMap.API.StarMapBeforeMainAttribute

- `void .ctor()`

### StarMap.API.StarMapImmediateLoadAttribute

- `void .ctor()`

### StarMap.API.StarMapModAttribute

- `void .ctor()`

### StarMap.API.StarMapUnloadAttribute

- `void .ctor()`
