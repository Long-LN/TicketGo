using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Lib.Utils.Enum
{
    /// <summary>
    /// Represents a base class for creating strongly typed enumerations with associated values and additional metadata.
    /// Provides functionality to retrieve all defined enumeration instances and to find a specific instance by its
    /// identifier.
    /// </summary>
    /// <remarks>This class uses lazy initialization to cache all enumeration instances, which improves
    /// performance when accessing the collection multiple times. It is intended to be inherited by specific enumeration
    /// types to provide type-safe, extensible enumerations with custom properties.</remarks>
    /// <typeparam name="TEnum">The type of the enumeration that inherits from this class.</typeparam>
    /// <typeparam name="TValue">The type of the value associated with each enumeration instance. Must implement <see cref="IComparable"/>.</typeparam>
    public class Enumeration<TEnum, TValue> : Enumeration<TValue>
    where TEnum : Enumeration<TEnum, TValue>
    where TValue : IComparable
    {
        /// <summary>
        /// Initializes a new instance of the Enumeration class with the specified identifier, name, and color.
        /// </summary>
        /// <remarks>This constructor is protected and intended for use by derived classes to create
        /// specific enumeration instances.</remarks>
        /// <param name="id">The unique identifier for the enumeration value.</param>
        /// <param name="name">The name associated with the enumeration value.</param>
        /// <param name="description">The color representation of the enumeration value.</param>
        protected Enumeration(TValue id, string name, string description) : base(id, name, description)
        {
        }


        private static readonly Lazy<IReadOnlyCollection<TEnum>> _allItems =
            new Lazy<IReadOnlyCollection<TEnum>>(() =>
            {
                var fields = typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
                return fields.Select(f => f.GetValue(null)).Cast<TEnum>().ToList().AsReadOnly();
            });

        /// <summary>
        /// Lấy toàn bộ Enumeration với kiểu Enum đã định nghĩa
        /// </summary>
        /// <returns></returns>
        public static IEnumerable<TEnum> GetAll()
        {
            return _allItems.Value;
        }

        /// <summary>
        /// Lấy ra một Enumeration theo id với kiểu Enum đã định nghĩa
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public static TEnum GetById(TValue id)
        {
            return _allItems.Value.FirstOrDefault(x => id.CompareTo(x.Id) == 0);
        }
    }

    /// <summary>
    /// Represents a base class for creating strongly-typed enumerations, providing unique identification and
    /// descriptive names for enumeration values.
    /// </summary>
    /// <remarks>This class is marked as obsolete and should not be used in new development. It provides
    /// methods to retrieve enumeration values by ID and to compare enumeration instances.</remarks>
    /// <typeparam name="TypeId">The type of the unique identifier for the enumeration, which must implement the IComparable interface.</typeparam>
    [Obsolete]
    public class Enumeration<TypeId> where TypeId : IComparable
    {
        /// <summary>
        /// Contructor của Enumeration, được sử dụng để khởi tạo các giá trị của Enumeration. Tham số id thường được sử dụng để xác định duy nhất mỗi giá trị enumeration, name thường được sử dụng để hiển thị hoặc mô tả ý nghĩa của giá trị enumeration, và description có thể cung cấp thông tin bổ sung về giá trị enumeration.
        /// </summary>
        /// <param name="id"></param>
        /// <param name="name"></param>
        /// <param name="description"></param>
        protected Enumeration(TypeId id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
        }
        /// <summary>
        /// Mô tả thêm về Enumeration hoặc thông tin phụ
        /// </summary>
        public string Description { get; }
        /// <summary>
        /// Tên enumeration, thường được sử dụng để hiển thị hoặc mô tả ý nghĩa của giá trị enumeration. Nó cung cấp một cách dễ đọc và thân thiện với người dùng để hiểu giá trị của enumeration thay vì chỉ dựa vào giá trị id.
        /// </summary>
        public string Name { get; }
        /// <summary>
        /// ID của Enumeration, thường được sử dụng để xác định duy nhất mỗi giá trị enumeration. Giá trị này có thể là một số nguyên, chuỗi hoặc bất kỳ kiểu dữ liệu nào khác tùy thuộc vào cách bạn thiết kế lớp Enumeration. ID thường được sử dụng trong các tình huống như lưu trữ trong cơ sở dữ liệu, truyền qua mạng hoặc khi bạn cần so sánh các giá trị enumeration với nhau.
        /// </summary>
        public TypeId Id { get; }

        /// <summary>
        /// Trả ra Name của Enumeration
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return Name;
        }

        /// <summary>
        /// Lấy toàn bộ Enumeration với kiểu Enum đã định nghĩa
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static IEnumerable<T> GetAll<T>() where T : Enumeration<TypeId>
        {
            var fields = typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            return fields.Select(f => f.GetValue(null)).Cast<T>();
        }

        /// <summary>
        /// Lấy ra một Enumeration theo id với kiểu Enum đã định nghĩa
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="id"></param>
        /// <returns></returns>
        public static T GetById<T>(TypeId id) where T : Enumeration<TypeId>
        {
            return GetAll<T>().ToList().FirstOrDefault(x => id.CompareTo(x.Id) == 0);
        }

        /// <summary>
        /// So sánh 2 Enumeration với nhau dựa trên kiểu Enum đã định nghĩa
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public override bool Equals(object obj)
        {
            var otherValue = obj as Enumeration<TypeId>;

            if (otherValue == null)
            {
                return false;
            }

            var typeMatches = GetType().Equals(obj.GetType());
            var valueMatches = Id.Equals(otherValue.Id);

            return typeMatches && valueMatches;
        }

        /// <summary>
        /// so sánh 2 Enumeration với nhau dựa trên kiểu Enum đã định nghĩa
        /// </summary>
        /// <param name="other"></param>
        /// <returns></returns>
        public int CompareTo(object other)
        {
            return Id.CompareTo(((Enumeration<TypeId>)other).Id);
        }

        /// <summary>
        /// Trả ra mã băm của Enumeration dựa trên kiểu Enum đã định nghĩa
        /// </summary>
        /// <remarks>Mã băm trả về phù hợp để sử dụng trong các thuật toán băm và cấu trúc dữ liệu
        /// như bảng băm. Phương thức ghi đè này ủy quyền cho triển khai cơ bản. Để có hành vi nhất quán, hãy đảm bảo
        /// rằng các đối tượng được coi là bằng nhau trả về cùng một mã băm.</remarks>
        /// <returns>Một số nguyên có 32 bit, là mã băm của đối tượng hiện tại.</returns>
        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }
}
