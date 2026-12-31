// Shows the figures of .sky files in Windows Explorer. Icon handlers run inside of Explorer, so this library does as little as possible: it only
// names the icon of a file, which Explorer loads itself, and leaves drawing to the Editor. That is also why it isn't written in C#.
#define COBJMACROS
#include <initguid.h>
#include <windows.h>
#include <propsys.h>
#include <shlobj.h>
#include <thumbcache.h>

DEFINE_GUID(CLSID_FigureIcons, 0x1449ec28, 0xa393, 0x4ca0, 0xa4, 0x32, 0x18, 0x49, 0xfb, 0x65, 0x1a, 0x8d);
DEFINE_GUID(CLSID_FigureThumbnails, 0x0eac1dc1, 0x255e, 0x4b2a, 0x9a, 0x35, 0x9e, 0xdf, 0xbf, 0x08, 0x2a, 0x80);

// IExtractIconW, IInitializeWithStream and IThumbnailProvider, whose ids not every compiler has in a library for C.
DEFINE_GUID(IID_IconSource, 0x000214fa, 0, 0, 0xc0, 0, 0, 0, 0, 0, 0, 0x46);
DEFINE_GUID(IID_FigureReader, 0xb824b49d, 0x22ac, 0x4161, 0xac, 0x8a, 0x99, 0x16, 0xe8, 0xfa, 0x3f, 0x7f);
DEFINE_GUID(IID_ThumbnailSource, 0xe357fccd, 0xa995, 0x4576, 0xb0, 0x1f, 0x23, 0x46, 0x30, 0x15, 0x4e, 0x96);

#define EDITOR_KEY L"CLSID\\{0EAC1DC1-255E-4B2A-9A35-9EDFBF082A80}"

#define FIGURE_FILE_SIZE 1024
#define CHARACTER_OFFSET 0x10
#define VARIANT_OFFSET 0x1C
#define IDENTITY_SIZE (VARIANT_OFFSET + sizeof(WORD))

// The upper bits of a variant are the year of the toy.
#define DESIGN_MASK 0x0FFF

#define LONGEST_ICON_NAME 32
#define LARGEST_PICTURE 512
#define PIXEL_SIZE 4
#define DRAWING_TIMEOUT 10000
#define LONGEST_COMMAND 1024

#ifndef FILE_ATTRIBUTE_RECALL_ON_OPEN
#define FILE_ATTRIBUTE_RECALL_ON_OPEN 0x00040000
#endif
#ifndef FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS
#define FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS 0x00400000
#endif
#define ONLY_ONLINE (FILE_ATTRIBUTE_OFFLINE | FILE_ATTRIBUTE_RECALL_ON_OPEN | FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS)

// IExtractIconW, which not every compiler describes completely for C.
typedef struct IconSource IconSource;
typedef struct
{
    HRESULT (WINAPI *QueryInterface)(IconSource *, REFIID, void **);
    ULONG (WINAPI *AddRef)(IconSource *);
    ULONG (WINAPI *Release)(IconSource *);
    HRESULT (WINAPI *GetIconLocation)(IconSource *, UINT, PWSTR, UINT, int *, UINT *);
    HRESULT (WINAPI *Extract)(IconSource *, PCWSTR, UINT, HICON *, HICON *, UINT);
} IconSourceMethods;
struct IconSource { const IconSourceMethods *lpVtbl; };

typedef struct
{
    IPersistFile file;
    IconSource icon;
    LONG references;
    BOOL isFigure;
    WORD character;
    WORD variant;
} IconHandler;

typedef struct
{
    IInitializeWithStream stream;
    IThumbnailProvider thumbnail;
    LONG references;
    BOOL isFigure;
    BYTE figure[FIGURE_FILE_SIZE + 1];
} ThumbnailHandler;

typedef struct
{
    IClassFactory factory;
    HRESULT (*create)(REFIID, void **);
} HandlerFactory;

static HINSTANCE library;
static LONG handlerCount;

static void *CreateHandler(size_t size)
{
    void *handler = HeapAlloc(GetProcessHeap(), HEAP_ZERO_MEMORY, size);
    if (handler)
        InterlockedIncrement(&handlerCount);
    return handler;
}

static ULONG ReleaseHandler(void *handler, LONG *references)
{
    ULONG remaining = InterlockedDecrement(references);
    if (remaining == 0)
    {
        HeapFree(GetProcessHeap(), 0, handler);
        InterlockedDecrement(&handlerCount);
    }
    return remaining;
}

static BOOL FileExists(PCWSTR path)
{
    return GetFileAttributesW(path) != INVALID_FILE_ATTRIBUTES;
}

static PWSTR FindFileName(PWSTR path)
{
    PWSTR name = path;
    for (; *path; path++)
    {
        if (*path == L'\\')
            name = path + 1;
    }
    return name;
}

/* Icons: Explorer names a file and asks where its icon is. */

static IconHandler *HandlerOfIcon(IconSource *icon)
{
    return CONTAINING_RECORD(icon, IconHandler, icon);
}

static HRESULT WINAPI IconFile_QueryInterface(IPersistFile *self, REFIID iid, void **result)
{
    IconHandler *handler = (IconHandler *)self;
    if (!result)
        return E_POINTER;

    if (IsEqualIID(iid, &IID_IUnknown) || IsEqualIID(iid, &IID_IPersist) || IsEqualIID(iid, &IID_IPersistFile))
        *result = &handler->file;
    else if (IsEqualIID(iid, &IID_IconSource))
        *result = &handler->icon;
    else
        *result = NULL;

    if (!*result)
        return E_NOINTERFACE;
    InterlockedIncrement(&handler->references);
    return S_OK;
}

static ULONG WINAPI IconFile_AddRef(IPersistFile *self)
{
    return InterlockedIncrement(&((IconHandler *)self)->references);
}

static ULONG WINAPI IconFile_Release(IPersistFile *self)
{
    return ReleaseHandler(self, &((IconHandler *)self)->references);
}

static HRESULT WINAPI IconFile_GetClassID(IPersistFile *self, CLSID *id)
{
    if (!id)
        return E_POINTER;
    *id = CLSID_FigureIcons;
    return S_OK;
}

static HRESULT WINAPI IconFile_IsDirty(IPersistFile *self)
{
    return S_FALSE;
}

static HRESULT WINAPI IconFile_Load(IPersistFile *self, LPCOLESTR path, DWORD mode)
{
    IconHandler *handler = (IconHandler *)self;
    BYTE identity[IDENTITY_SIZE];
    LARGE_INTEGER size;
    DWORD attributes, count;
    HANDLE file;

    if (!path)
        return E_POINTER;
    handler->isFigure = FALSE;

    // Reading a file that is only in the cloud would download it.
    attributes = GetFileAttributesW(path);
    if (attributes == INVALID_FILE_ATTRIBUTES || (attributes & (FILE_ATTRIBUTE_DIRECTORY | ONLY_ONLINE)))
        return S_OK;

    file = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, NULL, OPEN_EXISTING, FILE_FLAG_OPEN_NO_RECALL, NULL);
    if (file == INVALID_HANDLE_VALUE)
        return S_OK;

    if (GetFileSizeEx(file, &size) && size.QuadPart == FIGURE_FILE_SIZE
        && ReadFile(file, identity, sizeof(identity), &count, NULL) && count == sizeof(identity))
    {
        handler->character = MAKEWORD(identity[CHARACTER_OFFSET], identity[CHARACTER_OFFSET + 1]);
        handler->variant = MAKEWORD(identity[VARIANT_OFFSET], identity[VARIANT_OFFSET + 1]);
        handler->isFigure = TRUE;
    }
    CloseHandle(file);
    return S_OK;
}

static HRESULT WINAPI IconFile_Save(IPersistFile *self, LPCOLESTR path, BOOL remember)
{
    return E_NOTIMPL;
}

static HRESULT WINAPI IconFile_SaveCompleted(IPersistFile *self, LPCOLESTR path)
{
    return E_NOTIMPL;
}

static HRESULT WINAPI IconFile_GetCurFile(IPersistFile *self, LPOLESTR *path)
{
    return E_NOTIMPL;
}

static HRESULT WINAPI Icon_QueryInterface(IconSource *self, REFIID iid, void **result)
{
    return IconFile_QueryInterface(&HandlerOfIcon(self)->file, iid, result);
}

static ULONG WINAPI Icon_AddRef(IconSource *self)
{
    return IconFile_AddRef(&HandlerOfIcon(self)->file);
}

static ULONG WINAPI Icon_Release(IconSource *self)
{
    return IconFile_Release(&HandlerOfIcon(self)->file);
}

// The Editor names its icons in a way that these three steps lead to the same figure as its catalog.
static BOOL FindIcon(const IconHandler *handler, PCWSTR path, PWSTR name)
{
    wsprintfW(name, L"%u_%04X.ico", handler->character, handler->variant);
    if (FileExists(path))
        return TRUE;

    wsprintfW(name, L"%u_%03X.ico", handler->character, handler->variant & DESIGN_MASK);
    if (FileExists(path))
        return TRUE;

    wsprintfW(name, L"%u.ico", handler->character);
    return FileExists(path);
}

static HRESULT WINAPI Icon_GetIconLocation(IconSource *self, UINT request, PWSTR path, UINT capacity, int *index, UINT *flags)
{
    IconHandler *handler = HandlerOfIcon(self);
    DWORD length;
    PWSTR name;

    if (!path || !index || !flags)
        return E_POINTER;
    *index = 0;
    *flags = 0;

    length = GetModuleFileNameW(library, path, capacity);
    if (length == 0 || length >= capacity)
        return E_FAIL;
    name = FindFileName(path);
    if (capacity - (name - path) < LONGEST_ICON_NAME)
        return E_FAIL;

    if (!handler->isFigure || (request & GIL_DEFAULTICON) || !FindIcon(handler, path, name))
        lstrcpyW(name, L"figure-file.ico");
    return S_OK;
}

static HRESULT WINAPI Icon_Extract(IconSource *self, PCWSTR path, UINT index, HICON *largeIcon, HICON *smallIcon, UINT sizes)
{
    return S_FALSE;
}

static IPersistFileVtbl iconFileMethods =
{
    IconFile_QueryInterface, IconFile_AddRef, IconFile_Release, IconFile_GetClassID,
    IconFile_IsDirty, IconFile_Load, IconFile_Save, IconFile_SaveCompleted, IconFile_GetCurFile,
};

static const IconSourceMethods iconMethods =
{
    Icon_QueryInterface, Icon_AddRef, Icon_Release, Icon_GetIconLocation, Icon_Extract,
};

static HRESULT CreateIconHandler(REFIID iid, void **result)
{
    HRESULT status;
    IconHandler *handler = CreateHandler(sizeof(IconHandler));
    if (!handler)
        return E_OUTOFMEMORY;

    handler->file.lpVtbl = &iconFileMethods;
    handler->icon.lpVtbl = &iconMethods;
    handler->references = 1;
    status = IconFile_QueryInterface(&handler->file, iid, result);
    IconFile_Release(&handler->file);
    return status;
}

/* Thumbnails: Windows hands over the content of a file, in a process of its own, and the Editor draws the figure. */

static ThumbnailHandler *HandlerOfThumbnail(IThumbnailProvider *thumbnail)
{
    return CONTAINING_RECORD(thumbnail, ThumbnailHandler, thumbnail);
}

static HRESULT WINAPI Stream_QueryInterface(IInitializeWithStream *self, REFIID iid, void **result)
{
    ThumbnailHandler *handler = (ThumbnailHandler *)self;
    if (!result)
        return E_POINTER;

    if (IsEqualIID(iid, &IID_IUnknown) || IsEqualIID(iid, &IID_FigureReader))
        *result = &handler->stream;
    else if (IsEqualIID(iid, &IID_ThumbnailSource))
        *result = &handler->thumbnail;
    else
        *result = NULL;

    if (!*result)
        return E_NOINTERFACE;
    InterlockedIncrement(&handler->references);
    return S_OK;
}

static ULONG WINAPI Stream_AddRef(IInitializeWithStream *self)
{
    return InterlockedIncrement(&((ThumbnailHandler *)self)->references);
}

static ULONG WINAPI Stream_Release(IInitializeWithStream *self)
{
    return ReleaseHandler(self, &((ThumbnailHandler *)self)->references);
}

static HRESULT WINAPI Stream_Initialize(IInitializeWithStream *self, IStream *stream, DWORD mode)
{
    ThumbnailHandler *handler = (ThumbnailHandler *)self;
    ULONG length = 0, count;

    if (!stream)
        return E_POINTER;

    do
    {
        count = 0;
        if (FAILED(IStream_Read(stream, handler->figure + length, sizeof(handler->figure) - length, &count)))
            break;
        length += count;
    }
    while (count > 0 && length < sizeof(handler->figure));

    handler->isFigure = length == FIGURE_FILE_SIZE;
    return S_OK;
}

static BOOL ReadAll(HANDLE pipe, void *buffer, DWORD length)
{
    DWORD count;
    for (; length > 0; length -= count, buffer = (BYTE *)buffer + count)
    {
        if (!ReadFile(pipe, buffer, length, &count, NULL) || count == 0)
            return FALSE;
    }
    return TRUE;
}

static HBITMAP ReadPicture(HANDLE pipe, DWORD largestSize)
{
    BITMAPINFO info = { 0 };
    HBITMAP picture;
    void *pixels;
    DWORD size;

    if (!ReadAll(pipe, &size, sizeof(size)) || size == 0 || size > largestSize)
        return NULL;

    info.bmiHeader.biSize = sizeof(info.bmiHeader);
    info.bmiHeader.biWidth = (LONG)size;
    info.bmiHeader.biHeight = -(LONG)size;
    info.bmiHeader.biPlanes = 1;
    info.bmiHeader.biBitCount = PIXEL_SIZE * 8;
    info.bmiHeader.biCompression = BI_RGB;
    picture = CreateDIBSection(NULL, &info, DIB_RGB_COLORS, &pixels, NULL, 0);
    if (picture && !ReadAll(pipe, pixels, size * size * PIXEL_SIZE))
    {
        DeleteObject(picture);
        picture = NULL;
    }
    return picture;
}

// Only the two pipes are passed on, not whatever else the process around this library has open.
static HANDLE StartEditor(PWSTR command, HANDLE input, HANDLE output)
{
    HANDLE handles[2];
    PROCESS_INFORMATION process = { 0 };
    STARTUPINFOEXW startup = { 0 };
    SIZE_T length = 0;
    BOOL isStarted = FALSE;

    handles[0] = input;
    handles[1] = output;
    InitializeProcThreadAttributeList(NULL, 1, 0, &length);
    startup.lpAttributeList = HeapAlloc(GetProcessHeap(), 0, length);
    if (!startup.lpAttributeList)
        return NULL;

    startup.StartupInfo.cb = sizeof(startup);
    startup.StartupInfo.dwFlags = STARTF_USESTDHANDLES;
    startup.StartupInfo.hStdInput = input;
    startup.StartupInfo.hStdOutput = output;
    if (InitializeProcThreadAttributeList(startup.lpAttributeList, 1, 0, &length))
    {
        isStarted = UpdateProcThreadAttribute(startup.lpAttributeList, 0, PROC_THREAD_ATTRIBUTE_HANDLE_LIST, handles, sizeof(handles), NULL, NULL)
            && CreateProcessW(NULL, command, NULL, NULL, TRUE, CREATE_NO_WINDOW | EXTENDED_STARTUPINFO_PRESENT, NULL, NULL, &startup.StartupInfo, &process);
        DeleteProcThreadAttributeList(startup.lpAttributeList);
    }
    HeapFree(GetProcessHeap(), 0, startup.lpAttributeList);
    if (!isStarted)
        return NULL;

    CloseHandle(process.hThread);
    return process.hProcess;
}

// Both pipes have room for everything, so neither side waits for the other and the Editor can be given a time limit.
static HBITMAP DrawFigure(PWSTR command, const BYTE *figure, DWORD largestSize)
{
    SECURITY_ATTRIBUTES inheritable = { sizeof(inheritable), NULL, TRUE };
    HANDLE figureOutput, figureInput, pictureOutput, pictureInput, editor;
    HBITMAP picture = NULL;
    DWORD count, exitCode;

    if (!CreatePipe(&figureOutput, &figureInput, &inheritable, FIGURE_FILE_SIZE))
        return NULL;
    if (!CreatePipe(&pictureOutput, &pictureInput, &inheritable, sizeof(DWORD) + largestSize * largestSize * PIXEL_SIZE))
    {
        CloseHandle(figureOutput);
        CloseHandle(figureInput);
        return NULL;
    }

    editor = StartEditor(command, figureOutput, pictureInput);
    CloseHandle(figureOutput);
    CloseHandle(pictureInput);
    WriteFile(figureInput, figure, FIGURE_FILE_SIZE, &count, NULL);
    CloseHandle(figureInput);

    if (editor)
    {
        if (WaitForSingleObject(editor, DRAWING_TIMEOUT) != WAIT_OBJECT_0)
            TerminateProcess(editor, 1);
        else if (GetExitCodeProcess(editor, &exitCode) && exitCode == 0)
            picture = ReadPicture(pictureOutput, largestSize);
        CloseHandle(editor);
    }
    CloseHandle(pictureOutput);
    return picture;
}

static HRESULT WINAPI Thumbnail_QueryInterface(IThumbnailProvider *self, REFIID iid, void **result)
{
    return Stream_QueryInterface(&HandlerOfThumbnail(self)->stream, iid, result);
}

static ULONG WINAPI Thumbnail_AddRef(IThumbnailProvider *self)
{
    return Stream_AddRef(&HandlerOfThumbnail(self)->stream);
}

static ULONG WINAPI Thumbnail_Release(IThumbnailProvider *self)
{
    return Stream_Release(&HandlerOfThumbnail(self)->stream);
}

// An Editor from before this library doesn't know how to draw thumbnails and would open its window. A newer one has the library beside it.
static BOOL FindEditor(PWSTR program, DWORD capacity)
{
    WCHAR ownPath[MAX_PATH], libraryPath[MAX_PATH];
    DWORD size = capacity * sizeof(WCHAR), length = GetModuleFileNameW(library, ownPath, MAX_PATH);
    PWSTR name;

    if (length == 0 || length >= MAX_PATH
        || RegGetValueW(HKEY_CLASSES_ROOT, EDITOR_KEY, L"Editor", RRF_RT_REG_SZ, NULL, program, &size) != ERROR_SUCCESS)
        return FALSE;

    lstrcpynW(libraryPath, program, MAX_PATH);
    name = FindFileName(libraryPath);
    lstrcpynW(name, FindFileName(ownPath), (int)(MAX_PATH - (name - libraryPath)));
    return FileExists(libraryPath);
}

static HRESULT WINAPI Thumbnail_GetThumbnail(IThumbnailProvider *self, UINT size, HBITMAP *picture, WTS_ALPHATYPE *transparency)
{
    ThumbnailHandler *handler = HandlerOfThumbnail(self);
    WCHAR program[MAX_PATH], command[LONGEST_COMMAND];

    if (!picture || !transparency)
        return E_POINTER;
    *picture = NULL;
    *transparency = WTSAT_ARGB;

    if (!handler->isFigure || size == 0 || !FindEditor(program, MAX_PATH))
        return E_FAIL;

    size = min(size, LARGEST_PICTURE);
    wsprintfW(command, L"\"%s\" --thumbnail %u", program, size);
    *picture = DrawFigure(command, handler->figure, size);
    return *picture ? S_OK : E_FAIL;
}

static IInitializeWithStreamVtbl streamMethods =
{
    Stream_QueryInterface, Stream_AddRef, Stream_Release, Stream_Initialize,
};

static IThumbnailProviderVtbl thumbnailMethods =
{
    Thumbnail_QueryInterface, Thumbnail_AddRef, Thumbnail_Release, Thumbnail_GetThumbnail,
};

static HRESULT CreateThumbnailHandler(REFIID iid, void **result)
{
    HRESULT status;
    ThumbnailHandler *handler = CreateHandler(sizeof(ThumbnailHandler));
    if (!handler)
        return E_OUTOFMEMORY;

    handler->stream.lpVtbl = &streamMethods;
    handler->thumbnail.lpVtbl = &thumbnailMethods;
    handler->references = 1;
    status = Stream_QueryInterface(&handler->stream, iid, result);
    Stream_Release(&handler->stream);
    return status;
}

/* The entry points of the library. The factories live as long as it does, so they don't count references. */

static HRESULT WINAPI Factory_QueryInterface(IClassFactory *self, REFIID iid, void **result)
{
    if (!result)
        return E_POINTER;
    *result = IsEqualIID(iid, &IID_IUnknown) || IsEqualIID(iid, &IID_IClassFactory) ? self : NULL;
    return *result ? S_OK : E_NOINTERFACE;
}

static ULONG WINAPI Factory_AddRef(IClassFactory *self)
{
    return 2;
}

static ULONG WINAPI Factory_Release(IClassFactory *self)
{
    return 1;
}

static HRESULT WINAPI Factory_CreateInstance(IClassFactory *self, IUnknown *outer, REFIID iid, void **result)
{
    if (!result)
        return E_POINTER;
    *result = NULL;
    return outer ? CLASS_E_NOAGGREGATION : ((HandlerFactory *)self)->create(iid, result);
}

static HRESULT WINAPI Factory_LockServer(IClassFactory *self, BOOL isLocked)
{
    if (isLocked)
        InterlockedIncrement(&handlerCount);
    else
        InterlockedDecrement(&handlerCount);
    return S_OK;
}

static IClassFactoryVtbl factoryMethods =
{
    Factory_QueryInterface, Factory_AddRef, Factory_Release, Factory_CreateInstance, Factory_LockServer,
};

static HandlerFactory iconFactory = { { &factoryMethods }, CreateIconHandler };
static HandlerFactory thumbnailFactory = { { &factoryMethods }, CreateThumbnailHandler };

STDAPI DllGetClassObject(REFCLSID id, REFIID iid, void **result)
{
    if (!result)
        return E_POINTER;
    *result = NULL;
    if (IsEqualCLSID(id, &CLSID_FigureIcons))
        return Factory_QueryInterface(&iconFactory.factory, iid, result);
    if (IsEqualCLSID(id, &CLSID_FigureThumbnails))
        return Factory_QueryInterface(&thumbnailFactory.factory, iid, result);
    return CLASS_E_CLASSNOTAVAILABLE;
}

STDAPI DllCanUnloadNow(void)
{
    return handlerCount == 0 ? S_OK : S_FALSE;
}

BOOL WINAPI DllMain(HINSTANCE instance, DWORD reason, void *reserved)
{
    if (reason == DLL_PROCESS_ATTACH)
        library = instance;
    return TRUE;
}
